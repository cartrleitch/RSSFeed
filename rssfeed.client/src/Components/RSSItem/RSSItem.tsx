import type IRSSItem from "../../Interfaces/RSSItemInterface";
import TagPicker from "../TagPicker/TagPicker";
import SaveButton from "../SaveButton/SaveButton";
import "./RSSItem.css";

export default function RSSItem({ item }: { item: IRSSItem }) {
  function formatDuration(durationSeconds: number): string {
    const hours = Math.floor(durationSeconds / 3600);
    const minutes = Math.floor((durationSeconds % 3600) / 60);
    const seconds = Math.floor(durationSeconds % 60);
    const formattedHours = hours > 0 ? `${hours}:` : "";
    const formattedMinutes =
      minutes < 10 && hours > 0 ? `0${minutes}:` : `${minutes}:`;
    const formattedSeconds = seconds < 10 ? `0${seconds}` : `${seconds}`;
    return `${formattedHours}${formattedMinutes}${formattedSeconds}`;
  }
  return (
    <article key={item.id} className="rss-card">
      <a
        href={item.link}
        target="_blank"
        rel="noopener noreferrer"
        className="rss-thumb"
      >
        {item.thumbnailUrl ? (
          <img src={item.thumbnailUrl} alt={item.title} loading="lazy" />
        ) : (
          <div className="rss-thumb-placeholder" />
        )}

        {item.durationSeconds !== undefined &&
          item.durationSeconds !== null && (
            <span className="rss-duration">
              {formatDuration(item.durationSeconds)}
            </span>
          )}
      </a>
      <div className="rss-body">
        <h2 className="rss-title">
          <a href={item.link} target="_blank" rel="noopener noreferrer">
            {item.title}
          </a>
        </h2>
        <div className="rss-meta">
          {item.author && <span>{item.author}</span>}
          <time dateTime={item.pubDate as unknown as string}>
            {new Date(item.pubDate).toLocaleDateString(undefined, {
              year: "numeric",
              month: "short",
              day: "numeric",
            })}
          </time>
        </div>
        {item.description && <p className="rss-desc">{item.description}</p>}
      </div>
      <footer className="rss-footer">
        {item.id !== undefined && <TagPicker itemId={item.id} />}
        {item.id !== undefined && <SaveButton itemId={item.id} />}
      </footer>
    </article>
  );
}
