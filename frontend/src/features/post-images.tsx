import { useEffect, useRef, useState, type FormEvent } from "react";
import { ImagePlus, X } from "lucide-react";
import { api } from "../api/client";
import type { Post } from "../api/types";
import { ErrorState, Loading } from "../components/ui";

const maxImageSize = 2 * 1024 * 1024;
const imageTypes = ["image/jpeg", "image/png", "image/webp"];

export type PostInput = {
  content: string;
  image?: string;
  removeImage?: boolean;
};

function encodeImage(file: File) {
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result).split(",")[1]);
    reader.onerror = () => reject(new Error("Không thể đọc ảnh."));
    reader.readAsDataURL(file);
  });
}

export function PostPhoto({ post }: { post: Post }) {
  const container = useRef<HTMLDivElement>(null);
  const [visible, setVisible] = useState(
    typeof IntersectionObserver === "undefined",
  );
  const [source, setSource] = useState<string | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (visible || !container.current) return;
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) setVisible(true);
      },
      { rootMargin: "300px" },
    );
    observer.observe(container.current);
    return () => observer.disconnect();
  }, [visible]);

  useEffect(() => {
    if (!visible) return;
    const controller = new AbortController();
    let objectUrl: string | undefined;
    setSource(null);
    setError(null);
    api.getImage("/posts/" + post.id + "/image", controller.signal).then(
      (blob) => {
        if (controller.signal.aborted) return;
        objectUrl = URL.createObjectURL(blob);
        setSource(objectUrl);
      },
      (failure) => {
        if (!controller.signal.aborted) setError(failure);
      },
    );
    return () => {
      controller.abort();
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [post.id, post.updatedAt, attempt, visible]);

  return (
    <div className="post-photo" ref={container}>
      {error ? (
        <ErrorState error={error} retry={() => setAttempt(attempt + 1)} />
      ) : source ? (
        <img
          src={source}
          alt="Ảnh đính kèm bài viết"
          onError={() => setError(new Error("Không thể hiển thị ảnh."))}
        />
      ) : (
        <Loading />
      )}
    </div>
  );
}

export function PostForm({
  post,
  submit,
  pending,
  error,
  cancel,
}: {
  post?: Post;
  submit: (value: PostInput) => Promise<unknown>;
  pending: boolean;
  error: unknown;
  cancel?: () => void;
}) {
  const [text, setText] = useState(post?.content ?? "");
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [removeImage, setRemoveImage] = useState(false);
  const [fileError, setFileError] = useState<Error | null>(null);
  const [reading, setReading] = useState(false);
  const busy = pending || reading;

  useEffect(() => {
    if (!file) {
      setPreview(null);
      return;
    }
    const source = URL.createObjectURL(file);
    setPreview(source);
    return () => URL.revokeObjectURL(source);
  }, [file]);

  function selectImage(selected: File) {
    if (!imageTypes.includes(selected.type) || selected.size > maxImageSize) {
      setFileError(new Error("Chọn ảnh JPG, PNG hoặc WebP tối đa 2 MB."));
      return;
    }
    setFileError(null);
    setRemoveImage(false);
    setFile(selected);
  }

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    if (!text.trim() || busy) return;
    setFileError(null);
    setReading(true);
    let image: string | undefined;
    try {
      if (file) image = await encodeImage(file);
    } catch {
      setFileError(new Error("Không thể đọc ảnh. Vui lòng chọn lại ảnh."));
      setReading(false);
      return;
    }
    try {
      await submit({
        content: text.trim(),
        image,
        removeImage: removeImage || undefined,
      });
      setText("");
      setFile(null);
      setRemoveImage(false);
    } catch {
      // The mutation displays its own error.
    } finally {
      setReading(false);
    }
  }

  const showsImage = Boolean(file || (post?.hasImage && !removeImage));
  return (
    <form className="text-form post-form" onSubmit={onSubmit}>
      <textarea
        aria-label={post ? "Chỉnh sửa bài viết" : "Nội dung bài viết"}
        placeholder="Viết suy nghĩ của bạn…"
        value={text}
        onChange={(event) => setText(event.target.value)}
        maxLength={3000}
        rows={3}
        required
      />
      {showsImage && (
        <div className="post-photo-preview">
          {file
            ? preview && <img src={preview} alt="Ảnh xem trước" />
            : post && <PostPhoto post={post} />}
          <button
            className="icon-btn remove-photo"
            type="button"
            aria-label="Bỏ ảnh"
            disabled={busy}
            onClick={() => {
              setFile(null);
              setRemoveImage(Boolean(post?.hasImage));
              setFileError(null);
            }}
          >
            <X size={18} />
          </button>
        </div>
      )}
      <ErrorState error={fileError || error} />
      <div className="form-footer">
        <label className="btn secondary file-button post-photo-picker">
          <ImagePlus size={18} />
          {showsImage ? "Đổi ảnh" : "Thêm ảnh"}
          <input
            type="file"
            aria-label="Chọn ảnh bài viết"
            accept={imageTypes.join(",")}
            disabled={busy}
            onChange={(event) => {
              const selected = event.target.files?.[0];
              if (selected) selectImage(selected);
              event.target.value = "";
            }}
          />
        </label>
        <div className="row">
          <small>{text.length.toLocaleString("vi-VN")}/3.000</small>
          {cancel && (
            <button type="button" className="btn secondary" onClick={cancel}>
              Hủy
            </button>
          )}
          <button className="btn primary" disabled={!text.trim() || busy}>
            {post ? "Lưu thay đổi" : "Đăng bài"}
          </button>
        </div>
      </div>
    </form>
  );
}
