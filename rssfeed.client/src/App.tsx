import { useState, useCallback, useEffect } from "react";
import RSSItemGrid from "./Components/RSSItemGrid/RSSItemGrid";
import AddFeed from "./Components/AddFeed/AddFeed";
import useRSSItemFunctions from "./HelperFunctions/RSSItemFunctions";
import type IRSSItem from "./Interfaces/RSSItemInterface";
import "./App.css";

export default function App() {
  const { getRSSItems } = useRSSItemFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);

  const loadItems = useCallback(async () => {
    const items = await getRSSItems();
    setRSSItems(items ?? []);
  }, [getRSSItems]);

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
  }, [getRSSItems]);

  return (
    <div>
      <h1 id="tableLabel">RSS Feed</h1>
      <AddFeed onAdded={loadItems} />
      <RSSItemGrid rssItems={rssItems} />
    </div>
  );
}
