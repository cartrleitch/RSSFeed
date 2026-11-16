import type IFeed from "../../Interfaces/FeedInterface";
import "./NavBar.css";

interface NavBarProps {
  feeds: IFeed[];
  selectedFeedId: number | null;
  onSelect: (feedId: number | null) => void;
}

export default function NavBar({
  feeds,
  selectedFeedId,
  onSelect,
}: NavBarProps) {
  return (
    <nav className="navbar" aria-label="Feeds">
      <div className="nav-logo">etc.</div>

      <button
        type="button"
        className={`nav-item${selectedFeedId === null ? " active" : ""}`}
        onClick={() => onSelect(null)}
      >
        Home
      </button>

      <div className="nav-heading">Feeds</div>

      <ul className="nav-list">
        {feeds.map((feed) => {
          if (feed.id === undefined) {
            return null;
          }
          const feedId = feed.id;
          return (
            <li key={feedId}>
              <button
                type="button"
                className={`nav-item${selectedFeedId === feedId ? " active" : ""}`}
                onClick={() => onSelect(feedId)}
                title={feed.title || feed.link}
              >
                {feed.title || feed.link}
              </button>
            </li>
          );
        })}
      </ul>
      <div className="nav-heading">Saved</div>
    </nav>
  );
}
