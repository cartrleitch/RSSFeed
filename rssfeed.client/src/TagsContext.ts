import { createContext, useContext } from "react";
import type ITag from "./Interfaces/TagInterface";
import type IRSSItemTag from "./Interfaces/RSSItemTagInterface";

export interface TagsContextValue {
  tags: ITag[];
  itemTags: IRSSItemTag[];
  toggleTag: (itemId: number, tagId: string) => Promise<void>;
  createAndAssign: (itemId: number, name: string) => Promise<void>;
}

export const TagsContext = createContext<TagsContextValue | null>(null);

export function useTags() {
  const ctx = useContext(TagsContext);
  if (!ctx) throw new Error("useTags must be used inside TagsContext.Provider");
  return ctx;
}
