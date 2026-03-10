import { useReducer, useRef, useEffect, useCallback, useState } from "react";
import {
  HubConnectionBuilder,
  HubConnection,
  HubConnectionState,
} from "@microsoft/signalr";
import {
  HubMethods,
  type MetadataPayload,
  type CharacterPayload,
  type JobCompletedPayload,
  type JobCancelledPayload,
  type JobFailedPayload,
  type JobStartedResponse,
} from "../types/hubContracts";
import type {
  ProcessingState,
  ProcessingAction,
  ConnectionStatus,
} from "../types/processing";

export const initialState: ProcessingState = { status: "idle" };

export function reducer(
  state: ProcessingState,
  action: ProcessingAction
): ProcessingState {
  switch (action.type) {
    case "CONNECTING":
      return { status: "connecting" };

    case "CONNECTED":
      return (state.status === "connecting" || state.status === "reconnecting")
        ? { status: "idle" }
        : state;

    case "JOB_STARTED":
      return {
        status: "processing",
        result: "",
        progress: 0,
        jobId: action.jobId,
        totalLength: 0,
      };

    case "METADATA_RECEIVED":
      if (state.status !== "processing") return state;
      return { ...state, totalLength: action.totalLength };

    case "CHAR_RECEIVED":
      if (state.status !== "processing") return state;
      return {
        ...state,
        result: state.result + action.character,
      };

    case "COMPLETED":
      if (state.status !== "processing") return state;
      return { status: "completed", result: state.result };

    case "CANCELLED":
      if (state.status === "processing") {
        return {
          status: "cancelled",
          result: state.result,
          charsReceived: action.charsReceived,
        };
      }
      return state;

    case "FAILED":
      if (state.status === "processing") {
        return {
          status: "error",
          message: action.error,
          partialResult: state.result,
        };
      }
      return { status: "error", message: action.error };

    case "RECONNECTING":
      if (state.status === "processing") {
        return {
          status: "reconnecting",
          result: state.result,
          progress: state.progress,
          totalLength: state.totalLength,
        };
      }
      return state;

    case "RECONNECTED":
      return { status: "idle" };

    case "CONNECTION_LOST_DURING_PROCESSING":
      return {
        status: "error",
        message:
          "Connection lost. Your progress has been saved. Click Process to try again.",
        partialResult: action.partialResult,
      };

    case "DISCONNECTED":
      if (
        state.status === "processing" ||
        state.status === "reconnecting"
      ) {
        return {
          status: "error",
          message: "Connection lost. Please refresh the page.",
          partialResult: state.result,
        };
      }
      return state;

    case "RESET":
      return { status: "idle" };

    default:
      return state;
  }
}

export function useProcessingStream(hubUrl: string) {
  const [state, dispatch] = useReducer(reducer, initialState);
  const [connectionStatus, setConnectionStatus] =
    useState<ConnectionStatus>("disconnected");

  const connectionRef = useRef<HubConnection | null>(null);
  const charsReceivedRef = useRef<number>(0);
  const isMountedRef = useRef(true);
  const wasProcessingRef = useRef(false);
  const partialResultRef = useRef("");

  // Track processing state and partial result in refs for reconnection handler
  useEffect(() => {
    wasProcessingRef.current =
      state.status === "processing" || state.status === "reconnecting";
    if ("result" in state) {
      partialResultRef.current = state.result;
    }
  }, [state]);

  // Initialize SignalR connection
  useEffect(() => {
    // Local flag scoped to this effect instance — survives StrictMode double-mount
    let active = true;
    isMountedRef.current = true;

    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .build();

    // Server → Client event handlers
    connection.on(
      HubMethods.ReceiveMetadata,
      (payload: MetadataPayload) => {
        if (!active) return;
        dispatch({ type: "METADATA_RECEIVED", totalLength: payload.totalLength });
      }
    );

    connection.on(
      HubMethods.ReceiveCharacter,
      (payload: CharacterPayload) => {
        if (!active) return;
        charsReceivedRef.current = payload.index + 1;
        dispatch({
          type: "CHAR_RECEIVED",
          character: payload.character,
          index: payload.index,
        });
      }
    );

    connection.on(
      HubMethods.ProcessingCompleted,
      (_payload: JobCompletedPayload) => {
        if (!active) return;
        dispatch({ type: "COMPLETED" });
      }
    );

    connection.on(
      HubMethods.ProcessingCancelled,
      (_payload: JobCancelledPayload) => {
        if (!active) return;
        dispatch({
          type: "CANCELLED",
          charsReceived: charsReceivedRef.current,
        });
      }
    );

    connection.on(
      HubMethods.ProcessingFailed,
      (payload: JobFailedPayload) => {
        if (!active) return;
        dispatch({ type: "FAILED", error: payload.error });
      }
    );

    // Connection lifecycle (DELTA-4)
    connection.onreconnecting(() => {
      if (!active) return;
      setConnectionStatus("reconnecting");
      dispatch({ type: "RECONNECTING" });
    });

    connection.onreconnected(() => {
      if (!active) return;
      setConnectionStatus("connected");
      // Server cancelled our job via OnDisconnectedAsync during reconnection
      if (wasProcessingRef.current) {
        dispatch({
          type: "CONNECTION_LOST_DURING_PROCESSING",
          partialResult: partialResultRef.current,
        });
      } else {
        dispatch({ type: "RECONNECTED" });
      }
    });

    connection.onclose(() => {
      if (!active) return;
      setConnectionStatus("disconnected");
      dispatch({ type: "DISCONNECTED" });
    });

    // Start connection
    dispatch({ type: "CONNECTING" });
    setConnectionStatus("connecting");
    connection
      .start()
      .then(() => {
        if (!active) {
          connection.stop();
          return;
        }
        setConnectionStatus("connected");
        connectionRef.current = connection;
        dispatch({ type: "CONNECTED" });
      })
      .catch((err) => {
        console.error("SignalR connection failed:", err);
        if (active) {
          setConnectionStatus("disconnected");
          dispatch({
            type: "FAILED",
            error: "Failed to connect to server. Please refresh the page.",
          });
        }
      });

    return () => {
      active = false;
      isMountedRef.current = false;
      connection.stop();
      connectionRef.current = null;
    };
  }, [hubUrl]);

  // Inject progress into state for processing status
  const stateWithProgress: ProcessingState =
    state.status === "processing"
      ? { ...state, progress: state.totalLength > 0
          ? (charsReceivedRef.current / state.totalLength) * 100
          : 0 }
      : state;

  const startProcessing = useCallback(
    async (input: string) => {
      const connection = connectionRef.current;
      if (!connection || connection.state !== HubConnectionState.Connected) {
        dispatch({
          type: "FAILED",
          error: "Not connected to server.",
        });
        return;
      }

      // Reset counter
      charsReceivedRef.current = 0;

      try {
        const response: JobStartedResponse = await connection.invoke(
          HubMethods.StartProcessing,
          input
        );
        dispatch({ type: "JOB_STARTED", jobId: response.jobId });
      } catch (err) {
        const message =
          err instanceof Error ? err.message : "Failed to start processing.";
        dispatch({ type: "FAILED", error: message });
      }
    },
    []
  );

  const cancelProcessing = useCallback(async () => {
    const connection = connectionRef.current;
    if (!connection || connection.state !== HubConnectionState.Connected) return;

    try {
      await connection.invoke(HubMethods.CancelProcessing);
    } catch (err) {
      console.error("Cancel failed:", err);
    }
  }, []);

  const reset = useCallback(() => {
    charsReceivedRef.current = 0;
    dispatch({ type: "RESET" });
  }, []);

  return {
    state: stateWithProgress,
    connectionStatus,
    startProcessing,
    cancelProcessing,
    reset,
  };
}
