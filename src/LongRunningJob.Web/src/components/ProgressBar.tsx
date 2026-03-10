interface Props {
  progress: number;
  visible: boolean;
}

export function ProgressBar({ progress, visible }: Props) {
  if (!visible) return null;

  const rounded = Math.round(progress);

  return (
    <div className="mb-3">
      <div
        role="progressbar"
        aria-valuenow={rounded}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-label="Processing progress"
        style={{
          width: "100%",
          height: 24,
          backgroundColor: "#e9ecef",
          borderRadius: 6,
          overflow: "hidden",
          position: "relative",
        }}
      >
        <div
          style={{
            width: `${rounded}%`,
            height: "100%",
            backgroundColor: rounded < 100 ? "#0d6efd" : "#198754",
            transition: "width 0.3s ease, background-color 0.3s ease",
            borderRadius: 6,
          }}
        />
        <span
          style={{
            position: "absolute",
            top: "50%",
            left: "50%",
            transform: "translate(-50%, -50%)",
            fontSize: 12,
            fontWeight: 600,
            color: rounded > 50 ? "#fff" : "#333",
          }}
        >
          {rounded}%
        </span>
      </div>
    </div>
  );
}
