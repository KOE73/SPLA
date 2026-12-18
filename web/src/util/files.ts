const IMAGE_EXT = /\.(png|jpe?g|gif|webp|bmp)$/i;

export function isImageFile(file: File): boolean {
  return file.type.startsWith("image/") || (file.type === "" && IMAGE_EXT.test(file.name));
}

export function imageExtensionMime(name: string): string {
  const m = IMAGE_EXT.exec(name);
  if (!m) return "image/png";
  const ext = m[1].toLowerCase();
  return `image/${ext === "jpg" ? "jpeg" : ext}`;
}

export function isValidUtf8Text(bytes: Uint8Array): boolean {
  for (let i = 0; i < bytes.length; i++) {
    if (bytes[i] === 0) return false;
  }
  try {
    new TextDecoder("utf-8", { fatal: true }).decode(bytes);
    return true;
  } catch {
    return false;
  }
}

export function bytesToBase64(bytes: Uint8Array): string {
  const chunkSize = 0x8000;
  let binary = "";
  for (let i = 0; i < bytes.length; i += chunkSize) {
    const slice = bytes.subarray(i, Math.min(i + chunkSize, bytes.length));
    binary += String.fromCharCode(...slice);
  }
  return btoa(binary);
}

export async function readFilePayload(file: File): Promise<{
  name: string;
  contentType: string;
  bytes: Uint8Array;
  contentBase64: string;
  isText: boolean;
}> {
  const buffer = await file.arrayBuffer();
  const bytes = new Uint8Array(buffer);
  const isText = isValidUtf8Text(bytes);
  return {
    name: file.name,
    contentType: file.type || (isText ? "text/plain" : "application/octet-stream"),
    bytes,
    contentBase64: bytesToBase64(bytes),
    isText,
  };
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(bytes < 10 * 1024 ? 1 : 0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
