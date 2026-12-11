import RSSItemGrid from "../RSSItemGrid/RSSItemGrid";
import AddFeed from "../AddFeed/AddFeed";
import useRSSItemFunctions from "../../HelperFunctions/RSSItemFunctions";
import useFeedFunctions from "../../HelperFunctions/FeedFunctions";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import type IFeed from "../../Interfaces/FeedInterface";
import { useState, useCallback, useEffect } from "react";
import { useParams } from "react-router";

export default function MainFeed({
  setFeeds,
  feeds,
}: {
  setFeeds: React.Dispatch<React.SetStateAction<IFeed[]>>;
  feeds: IFeed[];
}) {
  const { getRSSItems } = useRSSItemFunctions();
  const { getFeeds } = useFeedFunctions();
  const { feedId } = useParams();
  const parsed = feedId === undefined ? null : Number(feedId);
  const selectedFeedId = parsed === null || isNaN(parsed) ? null : parsed;
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);

  const loadAll = useCallback(async () => {
    const [items, feedList] = await Promise.all([getRSSItems(), getFeeds()]);
    setRSSItems(items ?? []);
    setFeeds(feedList ?? []);
  }, [getRSSItems, getFeeds, setFeeds]);

  useEffect(() => {
    let cancelled = false;
    getRSSItems().then((items) => {
      if (!cancelled) {
        setRSSItems(items ?? []);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [getRSSItems, getFeeds]);

  const visibleItems =
    selectedFeedId === null
      ? rssItems
      : rssItems.filter((item) => item.feedId === selectedFeedId);

  const selectedFeed = feeds.find((feed) => feed.id === selectedFeedId);
  const pageTitle =
    selectedFeedId === null ? "Home" : (selectedFeed?.title ?? "");
  return (
    <main className="app-main" aria-labelledby="tableLabel">
      <header className="page-header">
        <h1 id="tableLabel" className="page-title">
          {pageTitle}
        </h1>
        <AddFeed onAdded={loadAll} />
      </header>
      <RSSItemGrid rssItems={visibleItems} />
    </main>
  );
}
