import { useEffect, useState } from "react";
import useRSSItemFunctions from "../../HelperFunctions/RSSItemFunctions";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import RSSItem from "../RSSItem/RSSItem";
import "./RSSItemGrid.css";
export default function RSSItemGrid() {
  const { getRSSItems } = useRSSItemFunctions();
  const [rssItems, setRSSItems] = useState<IRSSItem[]>([]);

  useEffect(() => {
    getRSSItems().then((items) => setRSSItems(items));
  }, [getRSSItems]);

  return (
    <div className="rss-grid">
      {rssItems.map((item) => (
          <RSSItem key={item.id} item={item} />
      ))}
    </div>
  );
}