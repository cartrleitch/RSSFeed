import { useEffect, useMemo, useRef, useState } from "react";
import { useTags } from "../../TagsContext";
import "./TagPicker.css";

export default function TagPicker({ itemId }: { itemId: number }) {
  const { tags, itemTags, toggleTag, createAndAssign } = useTags();
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");
  const [busy, setBusy] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);

  const assigned = useMemo(
    () =>
      new Set(
        itemTags.filter((x) => x.rssItemId === itemId).map((x) => x.tagId),
      ),
    [itemTags, itemId],
  );

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => {
      if (!rootRef.current?.contains(e.target as Node)) setOpen(false);
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") setOpen(false);
    };
    document.addEventListener("mousedown", onDown);
    document.addEventListener("keydown", onKey);
    return () => {
      document.removeEventListener("mousedown", onDown);
      document.removeEventListener("keydown", onKey);
    };
  }, [open]);

  const trimmed = query.trim();
  const needle = trimmed.toLowerCase();
  const matches = tags.filter((t) => t.name.toLowerCase().includes(needle));
  const exact = tags.find((t) => t.name.toLowerCase() === needle);

  async function handleCreate() {
    if (!trimmed || busy) return;
    setBusy(true);
    await createAndAssign(itemId, trimmed);
    setBusy(false);
    setQuery("");
  }

  function handleEnter() {
    if (exact?.id !== undefined) void toggleTag(itemId, exact.id);
    else void handleCreate();
  }

  return (
    <div className="tag-picker" ref={rootRef}>
      <button
        type="button"
        className="tag-picker-button"
        aria-haspopup="dialog"
        aria-expanded={open}
        onClick={() => {
          setQuery("");
          setOpen((o) => !o);
        }}
      >
        {assigned.size > 0 ? `Tags (${assigned.size})` : "Tag"}
      </button>

      {open && (
        <div className="tag-popover" role="dialog" aria-label="Assign tags">
          <input
            className="tag-popover-input"
            autoFocus
            placeholder="Search or create a tag"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleEnter()}
          />
          <ul className="tag-popover-list">
            {matches.map((tag) => {
              if (tag.id === undefined) return null;
              const tagId = tag.id;
              return (
                <li key={tagId}>
                  <label className="tag-popover-row">
                    <input
                      type="checkbox"
                      checked={assigned.has(tagId)}
                      onChange={() => toggleTag(itemId, tagId)}
                    />
                    <span>{tag.name}</span>
                  </label>
                </li>
              );
            })}
            {trimmed && !exact && (
              <li>
                <button
                  type="button"
                  className="tag-popover-create"
                  disabled={busy}
                  onClick={handleCreate}
                >
                  Create "{trimmed}"
                </button>
              </li>
            )}
            {!trimmed && matches.length === 0 && (
              <li className="tag-popover-empty">No tags yet</li>
            )}
          </ul>
        </div>
      )}
    </div>
  );
}
