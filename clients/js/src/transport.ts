export interface Transport {
  send(message: string): void;
  onMessage(handler: (message: string) => void): () => void;
}
