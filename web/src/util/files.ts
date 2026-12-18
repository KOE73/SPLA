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

const TEXT_EXT = /\.(csv|tsv|txt|log|xml|rdl|rdlc|sql|json|ya?ml|md|ini|conf|cfg|bat|cmd|ps1|cs|ts|js|py|html?|css)$/i;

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

function hasBinaryControlBytes(bytes: Uint8Array, limit = 4096): boolean {
  const n = Math.min(bytes.length, limit);
  for (let i = 0; i < n; i++) {
    const b = bytes[i];
    if (b < 0x20 && b !== 0x09 && b !== 0x0a && b !== 0x0c && b !== 0x0d) return true;
  }
  return false;
}

export function isLikelyTextBytes(bytes: Uint8Array, fileName?: string): boolean {
  if (bytes.length === 0) return true;
  // UTF-16 LE / BE with BOM (common for SSRS .rdl / Visual Studio XML exports)
  if (bytes.length >= 2 && ((bytes[0] === 0xff && bytes[1] === 0xfe) || (bytes[0] === 0xfe && bytes[1] === 0xff))) {
    return true;
  }
  if (hasBinaryControlBytes(bytes)) return false;
  if (isValidUtf8Text(bytes)) return true;
  if (fileName && TEXT_EXT.test(fileName)) return true;
  try {
    new TextDecoder("windows-1251", { fatal: false }).decode(bytes.subarray(0, Math.min(bytes.length, 4096)));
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
  const isText = isLikelyTextBytes(bytes, file.name);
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
