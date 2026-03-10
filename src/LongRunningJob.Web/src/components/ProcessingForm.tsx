import { useState, useEffect } from "react";
import type { ProcessingState } from "../types/processing";

interface Props {
  state: ProcessingState;
  onProcess: (input: string) => Promise<void> | void;
  onCancel: () => void;
  onReset: () => void;
}

// Must match backend ProcessingOptions.MaxInputLength (appsettings.json → Processing.MaxInputLength)
const MAX_INPUT_LENGTH = 10000;

export function ProcessingForm({ state, onProcess, onCancel, onReset }: Props) {
  const [input, setInput] = useState("");
  const [isCancelling, setIsCancelling] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isProcessing = state.status === "processing" || state.status === "reconnecting";
  const isIdle = state.status === "idle";
  const isDone =
    state.status === "completed" ||
    state.status === "cancelled" ||
    state.status === "error";

  const canProcess = isIdle && input.trim().length > 0 && !isSubmitting;
  const canCancel = state.status === "processing" && !isCancelling;

  // Reset guards when processing state changes
  useEffect(() => {
    if (!isProcessing) {
      setIsCancelling(false);
    }
  }, [isProcessing]);

  useEffect(() => {
    if (!isIdle) {
      setIsSubmitting(false);
    }
  }, [isIdle]);

  const handleProcess = async () => {
    if (!canProcess) return;
    setIsSubmitting(true);
    try {
      await onProcess(input.trim());
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleCancel = () => {
    if (!canCancel) return;
    setIsCancelling(true);
    onCancel();
  };

  const handleReset = () => {
    setInput("");
    onReset();
  };

  const handleKeyDown = async (e: React.KeyboardEvent) => {
    if (e.key === "Enter" && !e.shiftKey && canProcess) {
      e.preventDefault();
      await handleProcess();
    }
  };

  return (
    <div className="mb-3">
      <label htmlFor="input-text" className="form-label fw-semibold">
        Input Text
      </label>
      <textarea
        id="input-text"
        className="form-control"
        rows={3}
        value={input}
        onChange={(e) => setInput(e.target.value)}
        onKeyDown={handleKeyDown}
        disabled={isProcessing}
        maxLength={MAX_INPUT_LENGTH}
        placeholder="Enter text to process..."
      />
      <small className="text-muted">
        {input.length} / {MAX_INPUT_LENGTH} characters
      </small>

      <div className="d-flex gap-2 mt-3">
        <button
          className="btn btn-primary"
          onClick={handleProcess}
          disabled={!canProcess}
        >
          {isSubmitting ? "Starting..." : "Process"}
        </button>

        {isProcessing && (
          <button
            className="btn btn-danger"
            onClick={handleCancel}
            disabled={!canCancel}
          >
            {state.status === "reconnecting" ? "Reconnecting..." : isCancelling ? "Cancelling..." : "Cancel"}
          </button>
        )}

        {isDone && (
          <button className="btn btn-outline-secondary" onClick={handleReset}>
            New Processing
          </button>
        )}
      </div>
    </div>
  );
}
