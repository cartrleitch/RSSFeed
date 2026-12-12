import { useState, useEffect, useCallback } from "react";
import { Route, Routes } from "react-router";
import NavBar from "./Components/NavBar/NavBar";
import type IFeed from "./Interfaces/FeedInterface";
import MainFeed from "./Components/MainFeed/MainFeed";
import TagFeed from "./Components/TagFeed/TagFeed";
import ManageFeeds from "./Components/ManageFeeds/ManageFeeds";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import useTagFunctions from "./HelperFunctions/TagFunctions";
import useRSSItemTagFunctions from "./HelperFunctions/RSSItemTagFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import type ITag from "./Interfaces/TagInterface";
import type IRSSItemTag from "./Interfaces/RSSItemTagInterface";
import { TagsContext } from "./TagsContext";
import "./App.css";

export default function App() {
  const [feeds, setFeeds] = useState<IFeed[]>([]);
  const { getFeeds } = useFeedFunctions();
  const { getRSSItems } = useRSSItemFunctions();
  const { getTags } = useTagFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);
  const [tags, setTags] = useState<ITag[]>([]);
  const { createTag } = useTagFunctions();
  const { getRSSItemTags, createRSSItemTag, deleteRSSItemTag } =
    useRSSItemTagFunctions();
  const [itemTags, setItemTags] = useState<IRSSItemTag[]>([]);

  const loadAll = useCallback(async () => {
    const [items, feedList, tagList, itemTagList] = await Promise.all([
      getRSSItems(),
      getFeeds(),
      getTags(),
      getRSSItemTags(),
    ]);
    setRSSItems(items ?? []);
    setFeeds(feedList ?? []);
    setTags(tagList ?? []);
    setItemTags(itemTagList ?? []);
  }, [
    getRSSItems,
    getFeeds,
    getTags,
    getRSSItemTags,
    setFeeds,
    setTags,
    setItemTags,
  ]);

  // On mount, load current feeds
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

  // On mount, load current tags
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

  // On mount, load current item tags
  useEffect(() => {
    let cancelled = false;
    getRSSItemTags().then((list) => {
      if (!cancelled) setItemTags(list ?? []);
    });
    return () => {
      cancelled = true;
    };
  }, [getRSSItemTags]);

  const addItemTag = (created: IRSSItemTag) =>
    setItemTags((prev) =>
      prev.some((x) => x.id === created.id) ? prev : [...prev, created],
    );

  const toggleTag = async (itemId: number, tagId: number) => {
    const existing = itemTags.find(
      (x) => x.rssItemId === itemId && x.tagId === tagId,
    );
    if (existing?.id !== undefined) {
      setItemTags((prev) => prev.filter((x) => x !== existing)); // optimistic
      if (!(await deleteRSSItemTag(String(existing.id)))) {
        setItemTags((prev) => [...prev, existing]); // roll back
      }
      return;
    }
    const created = await createRSSItemTag(String(itemId), String(tagId));
    if (created) addItemTag(created);
  };

  const createAndAssign = async (itemId: number, name: string) => {
    const tag: ITag | undefined = await createTag(name);
    if (tag?.id === undefined) return;
    const tagId = tag.id;
    setTags((prev) =>
      prev.some((t) => t.id === tagId) ? prev : [...prev, tag],
    );
    const created = await createRSSItemTag(String(itemId), String(tagId));
    if (created) addItemTag(created);
  };

  return (
    <TagsContext.Provider
      value={{ tags, itemTags, toggleTag, createAndAssign }}
    >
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
              />
            }
          />
          <Route
            path="/groups/:tagId"
            element={<TagFeed loadAll={loadAll} />}
          />
        </Routes>
      </div>
    </TagsContext.Provider>
  );
}
