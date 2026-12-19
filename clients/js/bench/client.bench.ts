import { createClient, type Transport } from '../dist/index.js';

function echoTransport(): Transport {
  const handlers = new Set<(message: string) => void>();
  return {
    send(message) {
      const { id } = JSON.parse(message) as { id: number };
      queueMicrotask(() => {
        for (const handler of handlers) handler(`{"id":${id},"ok":true,"data":{"id":42}}`);
      });
    },
    onMessage(handler) {
      handlers.add(handler);
      return () => handlers.delete(handler);
    },
  };
}

async function measure(name: string, rounds: number, run: () => Promise<unknown>): Promise<void> {
  for (let i = 0; i < Math.min(rounds, 100); i++) await run();
  const start = performance.now();
  for (let i = 0; i < rounds; i++) await run();
  const elapsed = performance.now() - start;
  const heap = Math.round(process.memoryUsage().heapUsed / (1024 * 1024));
  console.log(`${name}: ${((rounds / elapsed) * 1000).toFixed(0)} rounds/s, ${(elapsed / rounds).toFixed(4)} ms/round, heap ${heap} MiB`);
}

const client = createClient(echoTransport());
await measure('one call', 100_000, () => client.play('fetch/user/42'));
await measure('10,000 pending calls', 20, () => Promise.all(Array.from({ length: 10_000 }, () => client.play('fetch/user/42'))));
