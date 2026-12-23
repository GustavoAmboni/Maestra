import type { Transport } from '../src/transport.js';

export class FakeTransport implements Transport {
  readonly sent: string[] = [];
  private readonly handlers = new Set<(message: string) => void>();

  send(message: string): void {
    this.sent.push(message);
  }

  onMessage(handler: (message: string) => void): () => void {
    this.handlers.add(handler);
    return () => this.handlers.delete(handler);
  }

  get requests(): { id: number; route: string; payload?: unknown }[] {
    return this.sent.map((message) => JSON.parse(message) as { id: number; route: string });
  }

  respond(index: number, body: object): void {
    this.deliver(JSON.stringify({ id: this.requests[index]!.id, ...body }));
  }

  deliver(message: string): void {
    for (const handler of this.handlers) handler(message);
  }
}
