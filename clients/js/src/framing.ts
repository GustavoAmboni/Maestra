const encoder = new TextEncoder();
const decoder = new TextDecoder();

export function encodeFrame(message: string): Uint8Array {
  const body = encoder.encode(message);
  const frame = new Uint8Array(4 + body.length);
  new DataView(frame.buffer).setUint32(0, body.length, true);
  frame.set(body, 4);
  return frame;
}

export class FrameDecoder {
  private buffer = new Uint8Array(0);

  constructor(private readonly maxFrameBytes = 16 * 1024 * 1024) {}

  push(chunk: Uint8Array): string[] {
    const joined = new Uint8Array(this.buffer.length + chunk.length);
    joined.set(this.buffer, 0);
    joined.set(chunk, this.buffer.length);
    const messages: string[] = [];
    let offset = 0;
    while (joined.length - offset >= 4) {
      const length = new DataView(joined.buffer, offset, 4).getUint32(0, true);
      if (length > this.maxFrameBytes) throw new RangeError(`Frame of ${length} bytes exceeds the limit of ${this.maxFrameBytes} bytes.`);
      if (joined.length - offset - 4 < length) break;
      messages.push(decoder.decode(joined.subarray(offset + 4, offset + 4 + length)));
      offset += 4 + length;
    }
    this.buffer = joined.slice(offset);
    return messages;
  }
}
