import { useCallback, useEffect, useRef, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface AdminPost {
  id: number;
  title: string;
  slug: string;
  excerpt: string;
  authorName: string;
  tags: string;
  status: string;
  publishedAt: string;
  categoryId: number;
  categoryName: string;
  commentCount: number;
  hasCover: boolean;
  hasAuthorPhoto: boolean;
  showAuthorPhoto: boolean;
}

interface CommentItem {
  id: number;
  authorName: string;
  body: string;
  createdAt: string;
}

interface CategoryItem {
  id: number;
  name: string;
  slug: string;
  count: number;
}

interface Detail {
  post: AdminPost;
  body: string;
  comments: CommentItem[];
}

const empty = {
  title: "",
  excerpt: "",
  authorName: "",
  tags: "",
  categoryId: 0,
  publishedAt: "",
  published: true,
  removeCover: false,
  showAuthorPhoto: false,
  removeAuthorPhoto: false,
};

interface Block {
  key: string;
  type: "text" | "heading" | "image";
  text: string;
  file: string;
  preview: string;
}

function fresh(type: Block["type"] = "text"): Block {
  return { key: crypto.randomUUID(), type, text: "", file: "", preview: "" };
}

function revokePreviews(list: Block[]) {
  list.forEach(block => {
    if (block.preview.startsWith("blob:")) URL.revokeObjectURL(block.preview);
  });
}

function parseBlocks(raw: string): Block[] {
  const text = raw.trim();
  if (text.startsWith("[")) {
    try {
      const data = JSON.parse(text) as { type?: string; text?: string; file?: string }[];
      if (Array.isArray(data)) {
        const blocks = data.map(item => ({
          key: crypto.randomUUID(),
          type: (item.type === "heading" || item.type === "image" ? item.type : "text") as Block["type"],
          text: item.text ?? "",
          file: item.file ?? "",
          preview: "",
        })).filter(block => block.type === "image" ? block.file : block.text.trim());
        if (blocks.length) return blocks;
      }
    } catch {
      /* El texto antiguo se parte en párrafos. */
    }
  }
  const parts = text.split(/\n{2,}/).map(part => part.trim()).filter(Boolean);
  if (!parts.length) return [fresh()];
  return parts.map(part => ({ ...fresh(), text: part }));
}

function serialize(blocks: Block[]) {
  return JSON.stringify(blocks
    .filter(block => block.type === "image" ? block.file : block.text.trim())
    .map(block => block.type === "image"
      ? { type: "image", text: block.text.trim(), file: block.file }
      : { type: block.type, text: block.text.trim() }));
}

function messageOf(err: unknown, fallback: string) {
  const e = err as { response?: { data?: { error?: string } } };
  return e.response?.data?.error ?? fallback;
}

function dayOf(iso: string) {
  return iso ? iso.slice(0, 10) : "";
}

export default function Blogs() {
  const canCreate = can("blogs.crear");
  const canEdit = can("blogs.editar");
  const canDelete = can("blogs.eliminar");
  const [posts, setPosts] = useState<AdminPost[]>([]);
  const [categories, setCategories] = useState<CategoryItem[]>([]);
  const [about, setAbout] = useState("");
  const [selected, setSelected] = useState<number | "new" | null>(null);
  const [form, setForm] = useState(empty);
  const [comments, setComments] = useState<CommentItem[]>([]);
  const [hasCover, setHasCover] = useState(false);
  const [coverUrl, setCoverUrl] = useState<string | null>(null);
  const [file, setFile] = useState<File | null>(null);
  const [hasAuthorPhoto, setHasAuthorPhoto] = useState(false);
  const [authorUrl, setAuthorUrl] = useState<string | null>(null);
  const [authorFile, setAuthorFile] = useState<File | null>(null);
  const [blocks, setBlocks] = useState<Block[]>([fresh()]);
  const [categoryName, setCategoryName] = useState("");
  const imageInput = useRef<HTMLInputElement>(null);
  const insertAt = useRef(0);
  const blocksRef = useRef(blocks);
  blocksRef.current = blocks;
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const loadLists = useCallback(async () => {
    const [postRes, categoryRes, aboutRes] = await Promise.all([
      api.get<AdminPost[]>("/blog/posts"),
      api.get<CategoryItem[]>("/blog/categories"),
      api.get<{ about: string }>("/blog/about"),
    ]);
    setPosts(postRes.data);
    setCategories(categoryRes.data);
    setAbout(aboutRes.data.about ?? "");
  }, []);

  useEffect(() => {
    loadLists().catch(err => setError(messageOf(err, "No se pudo cargar el blog.")));
  }, [loadLists]);

  useEffect(() => () => {
    if (coverUrl) URL.revokeObjectURL(coverUrl);
  }, [coverUrl]);

  useEffect(() => () => {
    if (authorUrl) URL.revokeObjectURL(authorUrl);
  }, [authorUrl]);

  useEffect(() => () => revokePreviews(blocksRef.current), []);

  const openNew = () => {
    setSelected("new");
    setForm({ ...empty, categoryId: categories[0]?.id ?? 0, publishedAt: new Date().toISOString().slice(0, 10) });
    setComments([]);
    revokePreviews(blocksRef.current);
    setBlocks([fresh()]);
    setHasCover(false);
    setFile(null);
    setAuthorFile(null);
    setHasAuthorPhoto(false);
    if (coverUrl) URL.revokeObjectURL(coverUrl);
    if (authorUrl) URL.revokeObjectURL(authorUrl);
    setCoverUrl(null);
    setAuthorUrl(null);
    setError(null);
  };

  const openPost = async (id: number) => {
    setError(null);
    setBusy(true);
    try {
      const res = await api.get<Detail>(`/blog/posts/${id}`);
      const post = res.data.post;
      setSelected(id);
      setForm({
        title: post.title,
        excerpt: post.excerpt,
        authorName: post.authorName,
        tags: post.tags,
        categoryId: post.categoryId,
        publishedAt: dayOf(post.publishedAt),
        published: post.status === "Published",
        removeCover: false,
        showAuthorPhoto: post.showAuthorPhoto,
        removeAuthorPhoto: false,
      });
      const nextBlocks = parseBlocks(res.data.body);
      const withPhotos = await Promise.all(nextBlocks.map(async block => {
        if (block.type !== "image" || !block.file) return block;
        try {
          const photo = await api.get(`/blog/images/${block.file}`, { responseType: "blob" });
          return { ...block, preview: URL.createObjectURL(photo.data) };
        } catch {
          return block;
        }
      }));
      revokePreviews(blocksRef.current);
      setBlocks(withPhotos);
      setComments(res.data.comments);
      setHasCover(post.hasCover);
      setFile(null);
      if (coverUrl) URL.revokeObjectURL(coverUrl);
      if (post.hasCover) {
        const fileRes = await api.get(`/blog/posts/${id}/cover`, { responseType: "blob" });
        setCoverUrl(URL.createObjectURL(fileRes.data));
      } else {
        setCoverUrl(null);
      }
      setHasAuthorPhoto(post.hasAuthorPhoto);
      setAuthorFile(null);
      if (authorUrl) URL.revokeObjectURL(authorUrl);
      if (post.hasAuthorPhoto) {
        const authorRes = await api.get(`/blog/posts/${id}/author`, { responseType: "blob" });
        setAuthorUrl(URL.createObjectURL(authorRes.data));
      } else {
        setAuthorUrl(null);
      }
    } catch (err) {
      setError(messageOf(err, "No se pudo abrir el artículo."));
    } finally {
      setBusy(false);
    }
  };

  const save = async () => {
    setBusy(true);
    setError(null);
    const body = new FormData();
    body.append("title", form.title);
    body.append("excerpt", form.excerpt);
    body.append("body", serialize(blocks));
    body.append("authorName", form.authorName);
    body.append("tags", form.tags);
    body.append("categoryId", String(form.categoryId));
    body.append("publishedAt", form.publishedAt);
    body.append("published", form.published ? "true" : "false");
    body.append("removeCover", form.removeCover ? "true" : "false");
    body.append("showAuthorPhoto", form.showAuthorPhoto ? "true" : "false");
    body.append("removeAuthorPhoto", form.removeAuthorPhoto ? "true" : "false");
    if (file) body.append("cover", file);
    if (authorFile) body.append("authorPhoto", authorFile);
    try {
      if (selected === "new") {
        const res = await api.post<AdminPost>("/blog/posts", body);
        await loadLists();
        await openPost(res.data.id);
      } else if (typeof selected === "number") {
        await api.put(`/blog/posts/${selected}`, body);
        await loadLists();
        await openPost(selected);
      }
    } catch (err) {
      setError(messageOf(err, "No se pudo guardar el artículo."));
    } finally {
      setBusy(false);
    }
  };

  const removePost = async (id: number) => {
    if (!window.confirm("¿Eliminar este artículo y sus comentarios?")) return;
    setBusy(true);
    setError(null);
    try {
      await api.delete(`/blog/posts/${id}`);
      setSelected(null);
      await loadLists();
    } catch (err) {
      setError(messageOf(err, "No se pudo eliminar el artículo."));
    } finally {
      setBusy(false);
    }
  };

  const removeComment = async (id: number) => {
    setBusy(true);
    setError(null);
    try {
      await api.delete(`/blog/comments/${id}`);
      setComments(list => list.filter(item => item.id !== id));
      await loadLists();
    } catch (err) {
      setError(messageOf(err, "No se pudo eliminar el comentario."));
    } finally {
      setBusy(false);
    }
  };

  const addCategory = async () => {
    setBusy(true);
    setError(null);
    try {
      await api.post("/blog/categories", { name: categoryName });
      setCategoryName("");
      await loadLists();
    } catch (err) {
      setError(messageOf(err, "No se pudo crear la categoría."));
    } finally {
      setBusy(false);
    }
  };

  const removeCategory = async (id: number) => {
    setBusy(true);
    setError(null);
    try {
      await api.delete(`/blog/categories/${id}`);
      await loadLists();
    } catch (err) {
      setError(messageOf(err, "No se pudo eliminar la categoría."));
    } finally {
      setBusy(false);
    }
  };

  const saveAbout = async () => {
    setBusy(true);
    setError(null);
    try {
      const res = await api.put<{ about: string }>("/blog/about", { about });
      setAbout(res.data.about);
    } catch (err) {
      setError(messageOf(err, "No se pudo guardar el texto."));
    } finally {
      setBusy(false);
    }
  };

  const updateBlock = (index: number, patch: Partial<Block>) => {
    setBlocks(list => list.map((block, i) => i === index ? { ...block, ...patch } : block));
  };

  const moveBlock = (index: number, direction: -1 | 1) => {
    setBlocks(list => {
      const target = index + direction;
      if (target < 0 || target >= list.length) return list;
      const next = [...list];
      const [item] = next.splice(index, 1);
      next.splice(target, 0, item);
      return next;
    });
  };

  const removeBlock = (index: number) => {
    setBlocks(list => {
      const gone = list[index];
      if (gone?.preview.startsWith("blob:")) URL.revokeObjectURL(gone.preview);
      const next = list.filter((_, i) => i !== index);
      return next.length ? next : [fresh()];
    });
  };

  const chooseImage = (index: number) => {
    insertAt.current = index;
    imageInput.current?.click();
  };

  const placeImage = async (photo: File | null) => {
    if (!photo) return;
    setBusy(true);
    setError(null);
    try {
      const payload = new FormData();
      payload.append("file", photo);
      const res = await api.post<{ fileName: string }>("/blog/images", payload);
      const preview = URL.createObjectURL(photo);
      const block = { ...fresh("image"), file: res.data.fileName, preview };
      const index = insertAt.current;
      setBlocks(list => {
        const next = [...list];
        next.splice(Math.min(index, next.length), 0, block);
        return next;
      });
    } catch (err) {
      setError(messageOf(err, "No se pudo subir la foto."));
    } finally {
      setBusy(false);
    }
  };

  const writable = selected === "new" ? canCreate : canEdit;

  return (
    <div className="p-6 max-w-5xl">
      <div className="flex items-center justify-between gap-3 flex-wrap mb-4">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Blog</h1>
          <p className="text-sm text-gray-500 mt-1">
            Artículos, categorías y el texto de la barra lateral del sitio.
          </p>
        </div>
        {canCreate && (
          <button type="button" onClick={openNew} className="px-4 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold">
            Nueva entrada
          </button>
        )}
      </div>

      {error && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {error}
        </div>
      )}

      <div className="bg-white border border-gray-200 rounded-xl overflow-hidden mb-6">
        {posts.length === 0 ? (
          <p className="text-sm text-gray-500 p-4">Todavía no hay artículos.</p>
        ) : posts.map(post => (
          <button
            key={post.id}
            type="button"
            onClick={() => openPost(post.id)}
            className="w-full text-left px-4 py-3 border-b border-gray-100 last:border-0 hover:bg-gray-50"
          >
            <span className="font-semibold text-gray-900">{post.title}</span>
            <span className="block text-xs text-gray-500 mt-1">
              {post.authorName} · {post.categoryName || "Sin categoría"} · {post.commentCount} comentarios · {post.status === "Published" ? "Publicado" : "Borrador"}
            </span>
          </button>
        ))}
      </div>

      {selected !== null && (
        <section className="bg-white border border-gray-200 rounded-xl p-4 mb-6">
          <h2 className="font-semibold text-gray-900 mb-3">{selected === "new" ? "Nueva entrada" : "Editar entrada"}</h2>
          <div className="grid gap-3">
            <label className="grid gap-1 text-sm text-gray-700">
              Título
              <input className="border border-gray-200 rounded-lg px-3 py-2" value={form.title} onChange={e => setForm({ ...form, title: e.target.value })} />
            </label>
            <label className="grid gap-1 text-sm text-gray-700">
              Resumen
              <textarea className="border border-gray-200 rounded-lg px-3 py-2" rows={2} value={form.excerpt} onChange={e => setForm({ ...form, excerpt: e.target.value })} />
            </label>
            <div className="grid gap-3">
              <div className="flex items-center justify-between gap-2 flex-wrap">
                <p className="text-sm font-semibold text-gray-900">Artículo</p>
                <div className="flex gap-2 flex-wrap">
                  <button type="button" className="px-3 py-1.5 rounded-lg border border-gray-200 text-sm" onClick={() => setBlocks(list => [...list, fresh("text")])}>Texto</button>
                  <button type="button" className="px-3 py-1.5 rounded-lg border border-gray-200 text-sm" onClick={() => setBlocks(list => [...list, fresh("heading")])}>Título</button>
                  <button type="button" className="px-3 py-1.5 rounded-lg border border-gray-200 text-sm" onClick={() => chooseImage(blocks.length)}>Foto</button>
                </div>
              </div>
              <p className="text-sm text-gray-500">
                Cada parte se ve en ese orden. La foto se coloca justo donde pulses «Foto debajo».
              </p>
              <input
                ref={imageInput}
                type="file"
                accept="image/jpeg,image/png,image/webp"
                className="hidden"
                onChange={event => { void placeImage(event.target.files?.[0] ?? null); event.target.value = ""; }}
              />
              {blocks.map((block, index) => (
                <div key={block.key} className="border border-gray-200 rounded-lg p-3 grid gap-2">
                  {block.type === "image" ? (
                    <>
                      {block.preview
                        ? <img src={block.preview} alt="" className="w-full max-h-56 object-cover rounded-md bg-gray-100" />
                        : <p className="text-sm text-gray-500">Foto sin vista previa</p>}
                      <input
                        className="border border-gray-200 rounded-lg px-3 py-2 text-sm"
                        placeholder="Texto alternativo, opcional"
                        value={block.text}
                        onChange={event => updateBlock(index, { text: event.target.value })}
                      />
                    </>
                  ) : (
                    <>
                      <select
                        className="border border-gray-200 rounded-lg px-3 py-2 text-sm w-36"
                        value={block.type}
                        onChange={event => updateBlock(index, { type: event.target.value === "heading" ? "heading" : "text" })}
                      >
                        <option value="text">Texto</option>
                        <option value="heading">Título</option>
                      </select>
                      <textarea
                        className="border border-gray-200 rounded-lg px-3 py-2 text-sm"
                        rows={block.type === "heading" ? 2 : 4}
                        placeholder={block.type === "heading" ? "1. Un título de sección" : "El párrafo"}
                        value={block.text}
                        onChange={event => updateBlock(index, { text: event.target.value })}
                      />
                    </>
                  )}
                  <div className="flex gap-2 flex-wrap">
                    <button type="button" className="text-sm text-gray-600" onClick={() => moveBlock(index, -1)} disabled={index === 0}>Subir</button>
                    <button type="button" className="text-sm text-gray-600" onClick={() => moveBlock(index, 1)} disabled={index === blocks.length - 1}>Bajar</button>
                    <button type="button" className="text-sm text-gray-600" onClick={() => chooseImage(index + 1)}>Foto debajo</button>
                    <button type="button" className="text-sm text-orange-600" onClick={() => removeBlock(index)}>Quitar</button>
                  </div>
                </div>
              ))}
            </div>
            <div className="grid sm:grid-cols-2 gap-3">
              <label className="grid gap-1 text-sm text-gray-700">
                Firma
                <input className="border border-gray-200 rounded-lg px-3 py-2" value={form.authorName} onChange={e => setForm({ ...form, authorName: e.target.value })} />
              </label>
              <label className="grid gap-1 text-sm text-gray-700">
                Categoría
                <select className="border border-gray-200 rounded-lg px-3 py-2" value={form.categoryId} onChange={e => setForm({ ...form, categoryId: Number(e.target.value) })}>
                  {categories.map(category => (
                    <option key={category.id} value={category.id}>{category.name}</option>
                  ))}
                </select>
              </label>
              <label className="grid gap-1 text-sm text-gray-700">
                Etiquetas
                <input className="border border-gray-200 rounded-lg px-3 py-2" placeholder="cabello, color" value={form.tags} onChange={e => setForm({ ...form, tags: e.target.value })} />
              </label>
              <label className="grid gap-1 text-sm text-gray-700">
                Fecha
                <input type="date" className="border border-gray-200 rounded-lg px-3 py-2" value={form.publishedAt} onChange={e => setForm({ ...form, publishedAt: e.target.value })} />
              </label>
            </div>
            <label className="flex items-center gap-2 text-sm text-gray-700">
              <input type="checkbox" checked={form.published} onChange={e => setForm({ ...form, published: e.target.checked })} />
              Publicado en el sitio
            </label>
            <label className="grid gap-1 text-sm text-gray-700">
              Portada
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp"
                onChange={e => {
                  const next = e.target.files?.[0] ?? null;
                  setFile(next);
                  if (coverUrl) URL.revokeObjectURL(coverUrl);
                  setCoverUrl(next ? URL.createObjectURL(next) : null);
                  if (next) setForm(current => ({ ...current, removeCover: false }));
                }}
              />
            </label>
            {coverUrl && <img src={coverUrl} alt="" className="w-40 h-28 object-cover rounded-lg bg-gray-100" />}
            {selected !== "new" && hasCover && !file && (
              <label className="flex items-center gap-2 text-sm text-gray-700">
                <input type="checkbox" checked={form.removeCover} onChange={e => setForm({ ...form, removeCover: e.target.checked })} />
                Quitar la portada
              </label>
            )}
            <label className="grid gap-1 text-sm text-gray-700">
              Foto de la estilista
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp"
                onChange={e => {
                  const next = e.target.files?.[0] ?? null;
                  setAuthorFile(next);
                  if (authorUrl) URL.revokeObjectURL(authorUrl);
                  setAuthorUrl(next ? URL.createObjectURL(next) : null);
                  if (next) setForm(current => ({ ...current, removeAuthorPhoto: false }));
                }}
              />
            </label>
            {authorUrl && <img src={authorUrl} alt="" className="w-24 h-28 object-cover rounded-lg bg-gray-100" />}
            <label className="flex items-center gap-2 text-sm text-gray-700">
              <input type="checkbox" checked={form.showAuthorPhoto} onChange={e => setForm({ ...form, showAuthorPhoto: e.target.checked })} />
              Mostrar la foto de la estilista en la página
            </label>
            {selected !== "new" && hasAuthorPhoto && !authorFile && (
              <label className="flex items-center gap-2 text-sm text-gray-700">
                <input type="checkbox" checked={form.removeAuthorPhoto} onChange={e => setForm({ ...form, removeAuthorPhoto: e.target.checked })} />
                Quitar la foto de la estilista
              </label>
            )}
            <div className="flex gap-2 flex-wrap">
              {writable && (
                <button type="button" disabled={busy} onClick={save} className="px-4 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold disabled:opacity-60">
                  Guardar
                </button>
              )}
              {typeof selected === "number" && canDelete && (
                <button type="button" disabled={busy} onClick={() => removePost(selected)} className="px-4 py-2 rounded-lg bg-orange-500 text-white text-sm font-semibold disabled:opacity-60">
                  Eliminar
                </button>
              )}
            </div>
          </div>

          {comments.length > 0 && (
            <div className="mt-5">
              <h3 className="font-semibold text-gray-900 mb-2">Comentarios</h3>
              {comments.map(comment => (
                <div key={comment.id} className="flex items-start justify-between gap-3 py-2 border-t border-gray-100">
                  <div>
                    <p className="text-sm font-semibold text-gray-900">{comment.authorName}</p>
                    <p className="text-sm text-gray-700">{comment.body}</p>
                  </div>
                  {canDelete && (
                    <button type="button" onClick={() => removeComment(comment.id)} className="text-sm text-orange-600 font-semibold">
                      Quitar
                    </button>
                  )}
                </div>
              ))}
            </div>
          )}
        </section>
      )}

      <div className="grid md:grid-cols-2 gap-6">
        <section className="bg-white border border-gray-200 rounded-xl p-4">
          <h2 className="font-semibold text-gray-900 mb-3">Categorías</h2>
          <ul className="mb-3">
            {categories.map(category => (
              <li key={category.id} className="flex items-center justify-between gap-2 py-2 border-b border-gray-100 text-sm">
                <span>{category.name} <span className="text-gray-400">({category.count})</span></span>
                {canDelete && (
                  <button type="button" onClick={() => removeCategory(category.id)} className="text-orange-600 font-semibold">Quitar</button>
                )}
              </li>
            ))}
          </ul>
          {canCreate && (
            <div className="flex gap-2">
              <input className="flex-1 border border-gray-200 rounded-lg px-3 py-2 text-sm" placeholder="Nueva categoría" value={categoryName} onChange={e => setCategoryName(e.target.value)} />
              <button type="button" disabled={busy || !categoryName.trim()} onClick={addCategory} className="px-3 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold disabled:opacity-60">
                Añadir
              </button>
            </div>
          )}
        </section>

        <section className="bg-white border border-gray-200 rounded-xl p-4">
          <h2 className="font-semibold text-gray-900 mb-3">Sobre el blog</h2>
          <textarea className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm" rows={5} value={about} onChange={e => setAbout(e.target.value)} />
          {canEdit && (
            <button type="button" disabled={busy} onClick={saveAbout} className="mt-3 px-4 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold disabled:opacity-60">
              Guardar texto
            </button>
          )}
        </section>
      </div>
    </div>
  );
}
