import { useState, useMemo } from "react";
import type IRSSItem from "../../Interfaces/RSSItemInterface";
import RSSItem from "../RSSItem/RSSItem";
import "./RSSItemGrid.css";

const RANGES = [
  { key: "all", label: "All time", days: null },
  { key: "day", label: "Past 24 hours", days: 1 },
  { key: "week", label: "Past week", days: 7 },
  { key: "month", label: "Past month", days: 30 },
  { key: "year", label: "Past year", days: 365 },
];

export default function RSSItemGrid({ rssItems }: { rssItems: IRSSItem[] }) {
  const [range, setRange] = useState("all");
  const [cutoff, setCutoff] = useState<number | null>(null);
  const [newestFirst, setNewestFirst] = useState(true);
  const [showShorts, setShowShorts] = useState(true);
  const [searchContent, setSearchContent] = useState("");
  function handleRangeChange(key: string) {
    const days = RANGES.find((r) => r.key === key)?.days ?? null;
    setRange(key);
    setCutoff(days === null ? null : Date.now() - days * 86_400_000);
  }

  const visibleItems = useMemo(() => {
    if (showShorts) {
      return rssItems
        .filter(
          (i) => cutoff === null || new Date(i.pubDate).getTime() >= cutoff,
        )
        .filter(
          (i) =>
            i.title.toLowerCase().includes(searchContent.toLowerCase()) ||
            i.description.toLowerCase().includes(searchContent.toLowerCase()) ||
            i.author == undefined ||
            i.author.toLowerCase().includes(searchContent.toLowerCase()),
        )
        .sort((a, b) => {
          const diff =
            new Date(a.pubDate).getTime() - new Date(b.pubDate).getTime();
          return newestFirst ? -diff : diff;
        });
    } else {
      return rssItems
        .filter(
          (i) => cutoff === null || new Date(i.pubDate).getTime() >= cutoff,
        )
        .filter(
          (i) =>
            i.durationSeconds === null ||
            i.durationSeconds === undefined ||
            i.durationSeconds > 180,
        )
        .filter(
          (i) =>
            i.title.toLowerCase().includes(searchContent.toLowerCase()) ||
            i.description.toLowerCase().includes(searchContent.toLowerCase()),
        )
        .sort((a, b) => {
          const diff =
            new Date(a.pubDate).getTime() - new Date(b.pubDate).getTime();
          return newestFirst ? -diff : diff;
        });
    }
  }, [rssItems, cutoff, newestFirst, showShorts, searchContent]);

  return (
    <>
      <div className="rss-toolbar">
        <input
          type="text"
          placeholder="Search..."
          className="rss-search"
          value={searchContent}
          onChange={(e) => setSearchContent(e.target.value)}
        />
        <label>
          {`Show Shorts (<3 min)`}
          <input
            type="checkbox"
            checked={showShorts}
            onChange={(e) => setShowShorts(e.target.checked)}
          ></input>
        </label>
        <label>
          Uploaded
          <select
            value={range}
            onChange={(e) => handleRangeChange(e.target.value)}
          >
            {RANGES.map((r) => (
              <option key={r.key} value={r.key}>
                {r.label}
              </option>
            ))}
          </select>
        </label>
        <label>
          Sort
          <select
            value={newestFirst ? "new" : "old"}
            onChange={(e) => setNewestFirst(e.target.value === "new")}
          >
            <option value="new">Newest first</option>
            <option value="old">Oldest first</option>
          </select>
        </label>
      </div>

      {visibleItems.length === 0 ? (
        <p className="rss-empty">No items in this time range.</p>
      ) : (
        <div className="rss-grid">
          {visibleItems.map((item) => (
            <RSSItem key={item.id} item={item} />
          ))}
        </div>
      )}
    </>
  );
}
