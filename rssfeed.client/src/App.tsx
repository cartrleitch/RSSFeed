import { useState, useCallback, useEffect } from "react";
import RSSItemGrid from "./Components/RSSItemGrid/RSSItemGrid";
import AddFeed from "./Components/AddFeed/AddFeed";
import NavBar from "./Components/NavBar/NavBar";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import type IFeed from "./Interfaces/FeedInterface";
import "./App.css";

export default function App() {
  const { getRSSItems } = useRSSItemFunctions();
  const { getFeeds } = useFeedFunctions();
  const [feeds, setFeeds] = useState<IFeed[]>([]);
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [selectedFeedId, setSelectedFeedId] = useState<number | null>(null);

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
    <div className="app-layout">
      <NavBar
        feeds={feeds}
        selectedFeedId={selectedFeedId}
        onSelect={setSelectedFeedId}
      />
      <main className="app-main" aria-labelledby="tableLabel">
        <header className="page-header">
          <h1 id="tableLabel" className="page-title">
            {pageTitle}
          </h1>
          <AddFeed onAdded={loadAll} />
        </header>
        <RSSItemGrid rssItems={visibleItems} />
      </main>
    </div>
  );
}
