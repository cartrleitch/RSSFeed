import { useState, useEffect, useCallback, useRef } from "react";
import { Route, Routes, useLocation } from "react-router";
import NavBar from "./Components/NavBar/NavBar";
import type IFeed from "./Interfaces/FeedInterface";
import MainFeed from "./Components/MainFeed/MainFeed";
import TagFeed from "./Components/TagFeed/TagFeed";
import ProfilePage from "./Components/ProfilePage/ProfilePage";
import ManageFeeds from "./Components/ManageFeeds/ManageFeeds";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import useTagFunctions from "./HelperFunctions/TagFunctions";
import useRSSItemTagFunctions from "./HelperFunctions/RSSItemTagFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import type ITag from "./Interfaces/TagInterface";
import type IRSSItemTag from "./Interfaces/RSSItemTagInterface";
import { TagsContext } from "./TagsContext";
import { useAuth } from "./AuthContext";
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
  const { pathname } = useLocation();
  const { logout, user } = useAuth();

  const pendingRemovals = useRef(new Map<number, IRSSItemTag>());

  const flushPendingRemovals = useCallback(async () => {
    const pending = [...pendingRemovals.current.values()];
    pendingRemovals.current.clear();
    for (const link of pending) {
      if (link.id !== undefined && !(await deleteRSSItemTag(String(link.id)))) {
        setItemTags((prev) =>
          prev.some((x) => x.id === link.id) ? prev : [...prev, link],
        );
      }
    }
  }, [deleteRSSItemTag]);

  useEffect(() => {
    return () => {
      void flushPendingRemovals();
    };
  }, [pathname, flushPendingRemovals]);

  useEffect(() => {
    const onHide = () => {
      void flushPendingRemovals();
    };
    window.addEventListener("pagehide", onHide);
    return () => {
      window.removeEventListener("pagehide", onHide);
    };
  }, [flushPendingRemovals]);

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
      pendingRemovals.current.set(existing.id, existing);
      setItemTags((prev) => prev.filter((x) => x.id !== existing.id));
      return;
    }

    const pending = [...pendingRemovals.current.values()].find(
      (x) => x.rssItemId === itemId && x.tagId === tagId,
    );
    if (pending?.id !== undefined) {
      pendingRemovals.current.delete(pending.id);
      addItemTag(pending);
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
        <NavBar
          feeds={feeds}
          tags={tags}
          onLogout={logout}
          email={user?.email}
        />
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
          <Route path="/profile" element={<ProfilePage />} />
        </Routes>
      </div>
    </TagsContext.Provider>
  );
}
