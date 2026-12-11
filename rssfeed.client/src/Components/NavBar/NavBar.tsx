import { useState } from "react";
import type IFeed from "../../Interfaces/FeedInterface";
import "./NavBar.css";

interface NavBarProps {
  feeds: IFeed[];
    selectedFeedId: number | null;
  onSelect: (feedId: number | null) => void;
}
function FeedAvatar({ feed }: { feed: IFeed }) {
  const [failed, setFailed] = useState(false);
  const name = feed.title || feed.link;

  if (!feed.imageUrl || failed) {
    return (
      <span className="nav-avatar nav-avatar-fallback" aria-hidden="true">
        {name.charAt(0).toUpperCase()}
      </span>
    );
  }
  return (
    <img
      className="nav-avatar"
      src={feed.imageUrl}
      alt=""
      loading="lazy"
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
    />
  );
}
export default function NavBar({
  feeds,
  selectedFeedId,
    onSelect,
}: NavBarProps) {
    const [selectedManageFeeds, setSelectedManageFeeds] = useState(false);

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
                <FeedAvatar feed={feed} />
                <span className="nav-label">{feed.title || feed.link}</span>
              </button>
            </li>
          );
        })}
      </ul>
          <div className="nav-heading">Groups</div>
      <button
        type="button"
        className={`nav-item${selectedManageFeeds ? " active" : ""}`}
        onClick={() => setSelectedManageFeeds(!selectedManageFeeds)}
      >
        Manage Feeds
      </button>
    </nav>
  );
}
