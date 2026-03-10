import { useProcessingStream } from "./hooks/useProcessingStream";
import { ErrorBoundary } from "./components/ErrorBoundary";
import { Layout } from "./components/Layout";
import { ProcessingForm } from "./components/ProcessingForm";
import { ProgressBar } from "./components/ProgressBar";
import { ResultDisplay } from "./components/ResultDisplay";

const HUB_URL = "/hubs/processing";

function App() {
  const { state, connectionStatus, startProcessing, cancelProcessing, reset } =
    useProcessingStream(HUB_URL);

  const isProcessing =
    state.status === "processing" || state.status === "reconnecting";

  const hasResult =
    state.status === "processing" ||
    state.status === "completed" ||
    state.status === "cancelled" ||
    state.status === "reconnecting" ||
    (state.status === "error" && !!state.partialResult);

  const resultText =
    "result" in state
      ? state.result
      : state.status === "error"
        ? state.partialResult ?? ""
        : "";

  const progress = (state.status === "processing" || state.status === "reconnecting") ? state.progress : 0;
  const isCompleted = state.status === "completed";

  return (
    <Layout connectionStatus={connectionStatus}>
      <ErrorBoundary>
        <ProcessingForm
          state={state}
          onProcess={startProcessing}
          onCancel={cancelProcessing}
          onReset={reset}
        />

        <ProgressBar progress={progress} visible={isProcessing} />

        <ResultDisplay result={resultText} visible={hasResult} isCompleted={isCompleted} />

        {state.status === "completed" && (
          <div className="alert alert-success" role="alert">
            Processing completed successfully.
          </div>
        )}

        {state.status === "cancelled" && (
          <div className="alert alert-warning" role="alert">
            Processing was cancelled after {state.charsReceived} characters.
          </div>
        )}

        {state.status === "error" && (
          <div className="alert alert-danger" role="alert">
            {state.message}
          </div>
        )}

        {state.status === "reconnecting" && (
          <div className="alert alert-info" role="alert">
            Reconnecting to server...
          </div>
        )}

        {state.status === "connecting" && (
          <div className="alert alert-info" role="alert">
            <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>
            Connecting to server...
          </div>
        )}
      </ErrorBoundary>
    </Layout>
  );
}

export default App;
