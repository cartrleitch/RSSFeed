import { useState, useEffect } from "react";
import { useParams } from "react-router";
import RSSItemGrid from "../RSSItemGrid/RSSItemGrid";
import useTagFunctions from "../../HelperFunctions/TagFunctions";
import useRSSItemTagFunctions from "../../HelperFunctions/RSSItemTagFunctions";
import { useTags } from "../../TagsContext";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import type ITag from "../../Interfaces/TagInterface";

export default function TagFeed() {
  const { getRSSItemsByTagId } = useRSSItemTagFunctions();
  const { getTagById } = useTagFunctions();
  const { tagId } = useParams();
  const { itemTags } = useTags();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [selectedTag, setSelectedTag] = useState<ITag>();
  const parsed = tagId === undefined ? null : Number(tagId);
  const selectedTagId = parsed === null || isNaN(parsed) ? null : parsed;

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

  const pageTitle = selectedTagId === null ? "Home" : (selectedTag?.name ?? "");
  return (
    <main className="app-main" aria-labelledby="tableLabel">
      <header className="page-header">
        <h1 id="tableLabel" className="page-title">
          {pageTitle}
        </h1>
      </header>
      <RSSItemGrid rssItems={rssItems} />
    </main>
  );
}
