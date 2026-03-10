import type { ConnectionStatus } from "../types/processing";

interface Props {
  status: ConnectionStatus;
}

const statusConfig: Record<
  ConnectionStatus,
  { color: string; label: string }
> = {
  connected: { color: "#28a745", label: "Connected" },
  connecting: { color: "#ffc107", label: "Connecting..." },
  reconnecting: { color: "#ffc107", label: "Reconnecting..." },
  disconnected: { color: "#dc3545", label: "Disconnected" },
};

export function ConnectionIndicator({ status }: Props) {
  const config = statusConfig[status];

  return (
    <div className="d-flex align-items-center gap-2" role="status" aria-label={`Connection status: ${config.label}`}>
      <span
        style={{
          width: 10,
          height: 10,
          borderRadius: "50%",
          backgroundColor: config.color,
          display: "inline-block",
          boxShadow: status === "connected" ? `0 0 6px ${config.color}` : "none",
        }}
      />
      <small className="text-muted">{config.label}</small>
    </div>
  );
}
