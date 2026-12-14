import { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router";
import RSSItemGrid from "../RSSItemGrid/RSSItemGrid";
import AddRSSItem from "../AddRSSItem/AddRSSItem";
import useTagFunctions from "../../HelperFunctions/TagFunctions";
import useRSSItemTagFunctions from "../../HelperFunctions/RSSItemTagFunctions";
import { useTags } from "../../TagsContext";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import "./TagFeed.css";
export default function TagFeed({ loadAll }: { loadAll: () => Promise<void> }) {
  const { getRSSItemsByTagId } = useRSSItemTagFunctions();
  const { deleteTag, updateTag } = useTagFunctions();
  const { tagId } = useParams();
  const { tags, itemTags } = useTags();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [editingTag, setEditingTag] = useState(false);
  const selectedTag = tags.find((tag) => tag.id === tagId);
  const selectedTagId = tagId ?? null;

  const nav = useNavigate();

  useEffect(() => {
    let cancelled = false;
    getRSSItemsByTagId(String(selectedTagId)).then((items) => {
      if (!cancelled) {
        setRSSItems(items ?? []);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [getRSSItemsByTagId, selectedTagId, itemTags]);

  const handleDeleteTag = async () => {
    if (selectedTagId !== null) {
      if (
        confirm(
          `Are you sure you want to delete the tag "${selectedTag?.name}"? This action cannot be undone.`,
        )
      ) {
        if (await deleteTag(selectedTagId)) {
          nav("/");
          await loadAll();
        }
      }
    }
  };

  const handleUpdateTag = async (newName: string) => {
    console.log("Updating tag with new name:", newName);
    if (selectedTagId !== null) {
      if (await updateTag(selectedTagId, newName)) {
        setEditingTag(false);
        await loadAll();
      }
    }
  };

  const pageTitle = selectedTagId === null ? "Home" : (selectedTag?.name ?? "");
  return (
    <main className="app-main" aria-labelledby="tableLabel">
      <header className="page-header">
        <div className="page-heading">
          <div className="page-title-container">
            {editingTag && selectedTag?.name != "Saved" ? (
              <input
                type="text"
                className="tag-title-input"
                defaultValue={selectedTag?.name}
                autoFocus
                aria-label="tag name"
                onKeyDown={(e) => {
                  if (e.key === "Enter") {
                    handleUpdateTag((e.target as HTMLInputElement).value);
                  }
                  if (e.key === "Escape") {
                    setEditingTag(false);
                  }
                }}
                onBlur={() => setEditingTag(false)}
              />
            ) : (
              <h1
                id="tableLabel"
                className="page-title editable-page-title"
                onClick={() => setEditingTag(true)}
              >
                {pageTitle}
              </h1>
            )}
          </div>
          {selectedTag?.name != "Saved" && (
            <button className="tag-delete" onClick={handleDeleteTag}>
              Delete
            </button>
          )}
        </div>
        <AddRSSItem onAdded={loadAll} />
      </header>
      <RSSItemGrid rssItems={rssItems} />
    </main>
  );
}
