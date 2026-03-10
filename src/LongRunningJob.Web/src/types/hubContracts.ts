// Server → Client event payloads
export interface MetadataPayload {
  totalLength: number;
}

export interface CharacterPayload {
  character: string;
  index: number;
}

export interface JobCompletedPayload {
  jobId: string;
}

export interface JobCancelledPayload {
  jobId: string;
}

export interface JobFailedPayload {
  jobId: string;
  error: string;
}

// Client → Server responses
export interface JobStartedResponse {
  jobId: string;
}

// Hub method names — single source of truth
export const HubMethods = {
  // Client → Server
  StartProcessing: "StartProcessing",
  CancelProcessing: "CancelProcessing",

  // Server → Client
  ReceiveMetadata: "ReceiveMetadata",
  ReceiveCharacter: "ReceiveCharacter",
  ProcessingCompleted: "ProcessingCompleted",
  ProcessingCancelled: "ProcessingCancelled",
  ProcessingFailed: "ProcessingFailed",
} as const;
