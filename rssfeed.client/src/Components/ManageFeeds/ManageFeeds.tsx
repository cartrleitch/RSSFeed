import type IFeed from "../../Interfaces/FeedInterface";
import FeedAvatar from "../FeedAvatar/FeedAvatar";
import AddFeed from "../AddFeed/AddFeed";
import "./ManageFeeds.css";
export default function ManageFeeds({
  feeds,
  loadAll,
}: {
  feeds: IFeed[];
  loadAll: () => Promise<void>;
}) {
  return (
    <main className="app-main" aria-labelledby="tableLabel">
      <header className="page-header">
        <h1 id="tableLabel" className="page-title">
          Manage Feeds
        </h1>
        <AddFeed onAdded={loadAll} />
      </header>

      <div>
        <ul className="manage-list">
          {feeds.map((feed) => {
            if (feed.id === undefined) {
              return null;
            }
            const feedId = feed.id;
            return (
              <li
                className="manage-item"
                title={feed.title || feed.link}
                key={feedId}
              >
                <FeedAvatar feed={feed} />
              <div className="manage-info">
                <span className="manage-name">{feed.title}</span>
              </div>
              <button
                type="button"
                className="manage-remove"
                aria-label={`Remove ${feed.title}`}
              >
                Remove
              </button>
              </li>
            );
          })}
        </ul>
      </div>
    </main>
  );
}
