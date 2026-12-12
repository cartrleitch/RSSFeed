import { useState, useEffect, useCallback } from "react";
import { Route, Routes } from "react-router";
import NavBar from "./Components/NavBar/NavBar";
import type IFeed from "./Interfaces/FeedInterface";
import MainFeed from "./Components/MainFeed/MainFeed";
import ManageFeeds from "./Components/ManageFeeds/ManageFeeds";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import useTagFunctions from "./HelperFunctions/TagFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import type ITag from "./Interfaces/TagInterface";
import "./App.css";

export default function App() {
  const [feeds, setFeeds] = useState<IFeed[]>([]);
  const { getFeeds } = useFeedFunctions();
  const { getRSSItems } = useRSSItemFunctions();
  const { getTags } = useTagFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [tags, setTags] = useState<ITag[]>([]);

  const loadAll = useCallback(async () => {
    const [items, feedList, tagList] = await Promise.all([
      getRSSItems(),
      getFeeds(),
      getTags(),
    ]);
    setRSSItems(items ?? []);
    setFeeds(feedList ?? []);
    setTags(tagList ?? []);
  }, [getRSSItems, getFeeds, getTags, setFeeds, setTags]);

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

  useEffect(() => {
    let cancelled = false;
    getTags().then((tagList) => {
      if (!cancelled) {
        setTags(tagList ?? []);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [getTags]);

  return (
    <div className="app-layout">
      <NavBar feeds={feeds} tags={tags} />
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
