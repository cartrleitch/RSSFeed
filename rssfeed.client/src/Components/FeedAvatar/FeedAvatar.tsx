import type IFeed from "../../Interfaces/FeedInterface";
import { useState } from "react";
import "./FeedAvatar.css";
export default function FeedAvatar({ feed }: { feed: IFeed }) {
  const [failed, setFailed] = useState(false);
  const name = feed.title || feed.link;

  if (!feed.imageUrl || failed) {
    return (
      <span className="avatar avatar-fallback" aria-hidden="true">
        {name.charAt(0).toUpperCase()}
      </span>
    );
  }
  return (
    <img
      className="avatar"
      src={feed.imageUrl}
      alt=""
      loading="lazy"
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
    />
  );
}
