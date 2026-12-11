import RSSItemGrid from "../RSSItemGrid/RSSItemGrid";
import AddFeed from "../AddFeed/AddFeed";
import useRSSItemFunctions from "../../HelperFunctions/RSSItemFunctions";
import useFeedFunctions from "../../HelperFunctions/FeedFunctions";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import type IFeed from "../../Interfaces/FeedInterface";

import { useState, useCallback, useEffect } from "react";

export default function MainFeed({
  selectedFeedId,
  setFeeds,
  feeds,
}: {
  selectedFeedId: number | null;
  setFeeds: React.Dispatch<React.SetStateAction<IFeed[]>>;
  feeds: IFeed[];
}) {
  const { getRSSItems } = useRSSItemFunctions();
  const { getFeeds } = useFeedFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);

  const loadAll = useCallback(async () => {
    const [items, feedList] = await Promise.all([getRSSItems(), getFeeds()]);
    setRSSItems(items ?? []);
    setFeeds(feedList ?? []);
  }, [getRSSItems, getFeeds]);

  useEffect(() => {
    let cancelled = false;
    Promise.all([getRSSItems(), getFeeds()]).then(([items, feedList]) => {
      if (!cancelled) {
        setRSSItems(items ?? []);
        setFeeds(feedList ?? []);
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
  const pageTitle = selectedFeed === undefined ? "Home" : selectedFeed?.title;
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
