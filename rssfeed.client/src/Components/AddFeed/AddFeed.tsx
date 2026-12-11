import { useState } from "react";
import useFeedFunctions from "../../HelperFunctions/FeedFunctions";
import "./AddFeed.css";
export default function AddFeed({
  onAdded,
}: {
  onAdded: () => void | Promise<void>;
}) {
  const [link, setLink] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const { createFeed } = useFeedFunctions();

  async function handleSubmit(e: React.SyntheticEvent) {
    e.preventDefault();
    if (!link.trim()) {
      return;
    }
    setSubmitting(true);
    try {
      const response = await createFeed(link.trim());
      console.log(response);
      await onAdded();
      setLink("");
    } catch (error) {
      console.error("Error creating feed:", error);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form className="add-feed" onSubmit={handleSubmit}>
      <input
        className="add-feed-input"
        type="url"
        placeholder="Paste an RSS feed URL"
        aria-label="Feed URL"
        value={link}
        onChange={(e) => setLink(e.target.value)}
      />
      <button
        className="add-feed-button"
        type="submit"
        disabled={submitting || !link.trim()}
      >
        {submitting ? "Adding..." : "Add Feed"}
      </button>
    </form>
  );
}
