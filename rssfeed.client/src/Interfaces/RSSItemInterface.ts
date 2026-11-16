export default interface RSSItem {
  id: number;
  feedGuid: string;
  title: string;
  link: string;
  description: string;
  author?: string;
  thumbnailUrl?: string;
  feedId: number;
  pubDate: Date;
}
