export class MaestroError extends Error {
  readonly code: string;

  constructor(code: string, message: string) {
    super(message);
    this.name = 'MaestroError';
    this.code = code;
  }
}
