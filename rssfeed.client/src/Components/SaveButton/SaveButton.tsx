import { useTags } from "../../TagsContext";
import "./SaveButton.css";

export default function SaveButton({ itemId }: { itemId: number }) {
  const { tags, toggleTag, itemTags } = useTags();
  const savedTagId = tags.find((t) => t.name === "Saved")?.id;
  const isSaved =
    savedTagId !== undefined &&
    itemTags.some((x) => x.rssItemId === itemId && x.tagId === savedTagId);

  return (
    <div className="save-button-container">
      <button
        type="button"
        className="save-button"
        onClick={() =>
          savedTagId !== undefined && toggleTag(itemId, savedTagId)
        }
      >
        {isSaved ? `Saved` : "Save"}
      </button>
    </div>
  );
}
