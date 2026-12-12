import { useState, useEffect, useCallback } from "react";
import { Route, Routes } from "react-router";
import NavBar from "./Components/NavBar/NavBar";
import type IFeed from "./Interfaces/FeedInterface";
import MainFeed from "./Components/MainFeed/MainFeed";
import ManageFeeds from "./Components/ManageFeeds/ManageFeeds";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import "./App.css";

export default function App() {
  const [feeds, setFeeds] = useState<IFeed[]>([]);
  const { getFeeds } = useFeedFunctions();
  const { getRSSItems } = useRSSItemFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);

  const loadAll = useCallback(async () => {
    const [items, feedList] = await Promise.all([getRSSItems(), getFeeds()]);
    setRSSItems(items ?? []);
    setFeeds(feedList ?? []);
  }, [getRSSItems, getFeeds, setFeeds]);

  useEffect(() => {
    let cancelled = false;
    getFeeds().then((feedList) => {
      if (!cancelled) {
        setFeeds(feedList ?? []);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [getFeeds]);

  return (
    <div className="app-layout">
      <NavBar feeds={feeds} />
      <Routes>
        <Route
          path="/"
          element={
            <MainFeed
              feeds={feeds}
              rssItems={rssItems}
              setRSSItems={setRSSItems}
              loadAll={loadAll}
            />
          }
        />
        <Route
          path="/manage-feeds"
          element={<ManageFeeds feeds={feeds} loadAll={loadAll} />}
        />
        <Route
          path="/feeds/:feedId"
          element={
            <MainFeed
              feeds={feeds}
              rssItems={rssItems}
              setRSSItems={setRSSItems}
              loadAll={loadAll}
            />
          }
        />
      </Routes>
    </div>
  );
}
