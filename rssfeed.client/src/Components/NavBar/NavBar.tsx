import { useState } from "react";
import { NavLink } from "react-router";
import type IFeed from "../../Interfaces/FeedInterface";
import "./NavBar.css";

interface NavBarProps {
  feeds: IFeed[];
}
function FeedAvatar({ feed }: { feed: IFeed }) {
  const [failed, setFailed] = useState(false);
  const name = feed.title || feed.link;

  if (!feed.imageUrl || failed) {
    return (
      <span className="nav-avatar nav-avatar-fallback" aria-hidden="true">
        {name.charAt(0).toUpperCase()}
      </span>
    );
  }
  return (
    <img
      className="nav-avatar"
      src={feed.imageUrl}
      alt=""
      loading="lazy"
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
    />
  );
}
export default function NavBar({ feeds }: NavBarProps) {
  return (
    <nav className="navbar" aria-label="Feeds">
      <div className="nav-logo">etc.</div>

      <NavLink to="/" className="nav-item">
        Home
      </NavLink>

      <div className="nav-heading">Feeds</div>
      <ul className="nav-list">
        {feeds.map((feed) => {
          if (feed.id === undefined) {
            return null;
          }
          const feedId = feed.id;
          return (
            <li key={feedId}>
              <NavLink
                to={`/feeds/${feedId}`}
                className="nav-item"
                title={feed.title || feed.link}
              >
                <FeedAvatar feed={feed} />
                <span className="nav-label">{feed.title || feed.link}</span>
              </NavLink>
            </li>
          );
        })}
      </ul>
      <div className="nav-heading">Groups</div>
      <NavLink to="/manage-feeds" className="nav-item" onClick={() => {}}>
        Manage Feeds
      </NavLink>
    </nav>
  );
}
