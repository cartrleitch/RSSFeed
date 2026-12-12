import { useState, useEffect, useMemo } from "react";
import { useParams, useNavigate } from "react-router";
import RSSItemGrid from "../RSSItemGrid/RSSItemGrid";
import useTagFunctions from "../../HelperFunctions/TagFunctions";
import useRSSItemTagFunctions from "../../HelperFunctions/RSSItemTagFunctions";
import { useTags } from "../../TagsContext";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import type ITag from "../../Interfaces/TagInterface";
import "./TagFeed.css";
export default function TagFeed({ loadAll }: { loadAll: () => Promise<void> }) {
  const { getRSSItemsByTagId } = useRSSItemTagFunctions();
  const { getTagById, deleteTag } = useTagFunctions();
  const { tagId } = useParams();
  const { itemTags } = useTags();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [selectedTag, setSelectedTag] = useState<ITag>();
  const parsed = tagId === undefined ? null : Number(tagId);
  const selectedTagId = parsed === null || isNaN(parsed) ? null : parsed;

  const nav = useNavigate();

  useEffect(() => {
    let cancelled = false;
    getTagById(String(selectedTagId)).then((tag) => {
      if (!cancelled) {
        setSelectedTag(tag ?? undefined);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [getTagById, selectedTagId]);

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
        if (await deleteTag(String(selectedTagId))) {
          nav("/");
          await loadAll();
        }
      }
    }
  };
  const visibleItems = useMemo(() => {
    const taggedItems = new Set(
      itemTags.filter((x) => x.tagId === selectedTagId).map((x) => x.rssItemId),
    );
    return rssItems.filter((item) => taggedItems.has(item.id ?? -1));
  }, [itemTags, rssItems, selectedTagId]);

  const pageTitle = selectedTagId === null ? "Home" : (selectedTag?.name ?? "");
  return (
    <main className="app-main" aria-labelledby="tableLabel">
      <header className="page-header">
        <h1 id="tableLabel" className="page-title">
          {pageTitle}
        </h1>
        {selectedTag?.name != "Saved" && (
          <button className="tag-delete" onClick={handleDeleteTag}>
            Delete Group
          </button>
        )}
      </header>
      <RSSItemGrid rssItems={visibleItems} />
    </main>
  );
}
