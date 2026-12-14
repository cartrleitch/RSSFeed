import { useState } from "react";
import { useParams } from "react-router";
import useRSSItemFunctions from "../../HelperFunctions/RSSItemFunctions";
import "./AddRSSItem.css";
export default function AddRSSItem({
  onAdded,
}: {
  onAdded: () => void | Promise<void>;
}) {
  const [link, setLink] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const { createSoloRSSItem } = useRSSItemFunctions();
  const { tagId } = useParams();
  const parsed = tagId === undefined ? null : Number(tagId);
  const selectedTagId = parsed === null || isNaN(parsed) ? null : parsed;

  async function handleSubmit(e: React.SyntheticEvent) {
    e.preventDefault();
    if (!link.trim()) {
      return;
    }
    setSubmitting(true);
    try {
      if (selectedTagId !== null) {
        const response = await createSoloRSSItem({
          url: link.trim(),
          tagId: selectedTagId,
        });
        console.log(response);
        await onAdded();
        setLink("");
      }
    } catch (error) {
      console.error("Error creating feed:", error);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form className="add-solorssitem" onSubmit={handleSubmit}>
      <input
        className="add-solorssitem-input"
        type="url"
        placeholder="Paste a URL"
        aria-label="Feed URL"
        value={link}
        onChange={(e) => setLink(e.target.value)}
      />
      <button
        className="add-solorssitem-button"
        type="submit"
        disabled={submitting || !link.trim()}
      >
        {submitting ? "Adding..." : "Add Item"}
      </button>
    </form>
  );
}
