const encoder = new TextEncoder();
const decoder = new TextDecoder();
const headerBytes = 4;

export const defaultMaxFrameBytes = 16 * 1024 * 1024;

export function encodeFrame(message: string): Uint8Array {
  const body = encoder.encode(message);
  const frame = new Uint8Array(headerBytes + body.length);
  new DataView(frame.buffer).setUint32(0, body.length, true);
  frame.set(body, headerBytes);
  return frame;
}

export class FrameDecoder {
  private chunks: Uint8Array[] = [];
  private size = 0;
  private needed = headerBytes;

  constructor(private readonly maxFrameBytes = defaultMaxFrameBytes) {}

  push(chunk: Uint8Array): string[] {
    this.chunks.push(chunk);
    this.size += chunk.length;
    if (this.size < this.needed) return [];
    const joined = this.join();
    const view = new DataView(joined.buffer, joined.byteOffset, joined.length);
    const messages: string[] = [];
    let offset = 0;
    this.needed = headerBytes;
    while (joined.length - offset >= headerBytes) {
      const length = view.getUint32(offset, true);
      if (length > this.maxFrameBytes) throw new RangeError(`Frame of ${length} bytes exceeds the limit of ${this.maxFrameBytes} bytes.`);
      const end = offset + headerBytes + length;
      if (joined.length < end) {
        this.needed = headerBytes + length;
        break;
      }
      messages.push(decoder.decode(joined.subarray(offset + headerBytes, end)));
      offset = end;
    }
    this.chunks = [joined.slice(offset)];
    this.size = joined.length - offset;
    return messages;
  }

  private join(): Uint8Array {
    const [only] = this.chunks;
    if (this.chunks.length === 1 && only !== undefined) return only;
    const joined = new Uint8Array(this.size);
    let offset = 0;
    for (const chunk of this.chunks) {
      joined.set(chunk, offset);
      offset += chunk.length;
    }
    return joined;
  }
}
