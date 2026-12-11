import { useState, useEffect } from "react";
import { Route, Routes } from "react-router";
import NavBar from "./Components/NavBar/NavBar";
import type IFeed from "./Interfaces/FeedInterface";
import MainFeed from "./Components/MainFeed/MainFeed";
import ManageFeeds from "./Components/ManageFeeds/ManageFeeds";
import useFeedFunctions from "./HelperFunctions/FeedFunctions";
import "./App.css";

export default function App() {
  const [feeds, setFeeds] = useState<IFeed[]>([]);
  const { getFeeds } = useFeedFunctions();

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
      <NavBar
        feeds={feeds}
      />
      <Routes>
        <Route
          path="/"
          element={<MainFeed setFeeds={setFeeds} feeds={feeds} />}
        />
        <Route path="/manage-feeds" element={<ManageFeeds />} />
        <Route
          path="/feeds/:feedId"
          element={<MainFeed setFeeds={setFeeds} feeds={feeds} />}
        />
      </Routes>
    </div>
  );
}
