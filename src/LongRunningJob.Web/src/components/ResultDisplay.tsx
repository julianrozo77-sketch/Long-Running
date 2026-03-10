interface Props {
  result: string;
  visible: boolean;
  isCompleted?: boolean;
}

export function ResultDisplay({ result, visible, isCompleted }: Props) {
  if (!visible) return null;

  return (
    <div className="mb-3">
      <label htmlFor="result-display" className="form-label fw-semibold">
        Result
      </label>
      <textarea
        id="result-display"
        readOnly
        value={result}
        className="form-control font-monospace"
        rows={5}
        style={{ resize: "vertical", backgroundColor: "#f8f9fa" }}
      />
      {isCompleted && (
        <div aria-live="polite" className="visually-hidden">
          Processing complete. Result: {result.length} characters.
        </div>
      )}
    </div>
  );
}
