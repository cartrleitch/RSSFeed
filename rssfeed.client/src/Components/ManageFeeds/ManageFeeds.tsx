import type IFeed from "../../Interfaces/FeedInterface";
import FeedAvatar from "../FeedAvatar/FeedAvatar";
import AddFeed from "../AddFeed/AddFeed";
import useFeedFunctions from "../../HelperFunctions/FeedFunctions";
import "./ManageFeeds.css";
export default function ManageFeeds({
  feeds,
  loadAll,
}: {
  feeds: IFeed[];
  loadAll: () => Promise<void>;
}) {
  const { deleteFeed } = useFeedFunctions();
  async function handleRemove(feedId: string) {
    try {
      const response = await deleteFeed(feedId);
      if (response) {
        await loadAll();
      } else {
        console.error(`Failed to delete feed with id ${feedId}`);
      }
    } catch (error) {
      console.error(`Error deleting feed with id ${feedId}:`, error);
    }
  }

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
                  onClick={() => handleRemove(String(feedId))}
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
