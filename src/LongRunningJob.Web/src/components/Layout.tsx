import type { ReactNode } from "react";
import type { ConnectionStatus } from "../types/processing";
import { ConnectionIndicator } from "./ConnectionIndicator";

interface Props {
  children: ReactNode;
  connectionStatus: ConnectionStatus;
}

export function Layout({ children, connectionStatus }: Props) {
  return (
    <div className="min-vh-100 bg-light">
      <nav className="navbar navbar-dark bg-dark">
        <div className="container">
          <span className="navbar-brand mb-0 h1">
            Long-Running Job Processor
          </span>
          <ConnectionIndicator status={connectionStatus} />
        </div>
      </nav>

      <main className="container py-4">
        <div className="row justify-content-center">
          <div className="col-lg-8">
            <div className="card shadow-sm">
              <div className="card-body p-4">{children}</div>
            </div>
          </div>
        </div>
      </main>

      <footer className="text-center text-muted py-3">
        <small>EPAM Test Task — .NET 9 + React + SignalR</small>
      </footer>
    </div>
  );
}
