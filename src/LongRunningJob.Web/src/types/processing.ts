export type ConnectionStatus =
  | "disconnected"
  | "connecting"
  | "connected"
  | "reconnecting";

export type ProcessingState =
  | { status: "idle" }
  | { status: "connecting" }
  | { status: "processing"; result: string; progress: number; jobId: string; totalLength: number }
  | { status: "completed"; result: string }
  | { status: "cancelled"; result: string; charsReceived: number }
  | { status: "reconnecting"; result: string; progress: number; totalLength: number }
  | { status: "error"; message: string; partialResult?: string };

export type ProcessingAction =
  | { type: "CONNECTING" }
  | { type: "CONNECTED" }
  | { type: "JOB_STARTED"; jobId: string }
  | { type: "METADATA_RECEIVED"; totalLength: number }
  | { type: "CHAR_RECEIVED"; character: string; index: number }
  | { type: "COMPLETED" }
  | { type: "CANCELLED"; charsReceived: number }
  | { type: "FAILED"; error: string }
  | { type: "RECONNECTING" }
  | { type: "RECONNECTED" }
  | { type: "CONNECTION_LOST_DURING_PROCESSING"; partialResult: string }
  | { type: "DISCONNECTED" }
  | { type: "RESET" };
