import { createClient, type Transport } from '../dist/index.js';

const collect = (globalThis as { gc?: () => void }).gc ?? (() => undefined);

function heapMiB(): number {
  collect();
  return process.memoryUsage().heapUsed / (1024 * 1024);
}

function echoTransport(): Transport & { pause(): void; resume(): void } {
  const handlers = new Set<(message: string) => void>();
  const held: number[] = [];
  let paused = false;
  const answer = (id: number): void => {
    for (const handler of handlers) handler(`{"id":${id},"ok":true,"data":{"id":42}}`);
  };
  return {
    send(message) {
      const { id } = JSON.parse(message) as { id: number };
      if (paused) held.push(id);
      else queueMicrotask(() => answer(id));
    },
    onMessage(handler) {
      handlers.add(handler);
      return () => handlers.delete(handler);
    },
    pause() {
      paused = true;
    },
    resume() {
      paused = false;
      for (const id of held.splice(0)) answer(id);
    },
  };
}

async function measure(name: string, rounds: number, run: () => Promise<unknown>): Promise<void> {
  for (let i = 0; i < Math.min(rounds, 100); i++) await run();
  const start = performance.now();
  for (let i = 0; i < rounds; i++) await run();
  const elapsed = performance.now() - start;
  console.log(`${name}: ${((rounds / elapsed) * 1000).toFixed(0)} rounds/s, ${(elapsed / rounds).toFixed(4)} ms/round`);
}

const transport = echoTransport();
const client = createClient(transport);
const playMany = (): Promise<unknown> => Promise.all(Array.from({ length: 10_000 }, () => client.play('fetch/user/42')));

await measure('one call', 100_000, () => client.play('fetch/user/42'));
await measure('10,000 pending calls', 20, playMany);

const before = heapMiB();
transport.pause();
const pending = playMany();
console.log(`10,000 pending calls hold ${(heapMiB() - before).toFixed(1)} MiB`);
transport.resume();
await pending;
