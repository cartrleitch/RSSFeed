import { NavLink } from "react-router";
import FeedAvatar from "../FeedAvatar/FeedAvatar";
import type IFeed from "../../Interfaces/FeedInterface";
import type ITag from "../../Interfaces/TagInterface";
import "./NavBar.css";

interface NavBarProps {
  feeds: IFeed[];
  tags: ITag[];
  onLogout?: () => void;
  email?: string;
}
export default function NavBar({ feeds, tags, onLogout, email }: NavBarProps) {
  return (
    <nav className="navbar" aria-label="Feeds">
      <div className="nav-logo">etc.</div>

      <NavLink to="/" className="nav-item">
        Home
      </NavLink>

      <div className="nav-section nav-titles">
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
      </div>
      <div className="nav-section nav-titles">
        <div className="nav-heading">Groups</div>
        <ul className="nav-list">
          {tags.map((tag) => {
            if (tag.id === undefined) {
              return null;
            }
            const tagId = tag.id;
            return (
              <li key={tagId}>
                <NavLink
                  to={`/groups/${tagId}`}
                  className="nav-item"
                  title={tag.name}
                >
                  <span className="nav-tag-icon" aria-hidden="true">
                    O
                  </span>
                  <span className="nav-label">{tag.name}</span>
                </NavLink>
              </li>
            );
          })}
        </ul>
      </div>

      <div className="nav-footer">
        {email && (
          <div className="nav-user" title={email}>
            {email}
          </div>
        )}
        <NavLink to="/manage-feeds" className="nav-item" onClick={() => {}}>
          Manage Feeds
        </NavLink>
        <NavLink to="/profile" className="nav-item" onClick={() => {}}>
          Profile
        </NavLink>
        {onLogout && (
          <button className="nav-logout-button" onClick={onLogout}>
            Log out
          </button>
        )}
      </div>
    </nav>
  );
}
