import { apiFetch } from "./Api.ts";
import { useCallback } from "react";
export default function useRSSItemTagFunctions() {
  const getRSSItemTags = useCallback(async () => {
    try {
      const response = await apiFetch(`/api/rssitemtags`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching RSS item tags:", error);
    }
  }, []);

  const getRSSItemTagById = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/rssitemtags/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching RSS item tag with id ${id}:`, error);
    }
  }, []);

  const getRSSItemsByTagId = useCallback(async (tagId: string) => {
    try {
      const response = await apiFetch(`/api/rssitemtags/${tagId}/rssitems`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching RSS items with tag id ${tagId}:`, error);
    }
  }, []);

  const createRSSItemTag = useCallback(
    async (rssItemTagId: string, tagId: string) => {
      try {
        const response = await apiFetch(`/api/rssitemtags`, {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
          },
          body: JSON.stringify({ rssItemTagId, tagId }),
        });
        if (!response.ok) {
          throw new Error(`HTTP error! status: ${response.status}`);
        }
        return response.json();
      } catch (error) {
        console.error("Error creating RSS item tag:", error);
      }
    },
    [],
  );

  const deleteRSSItemTag = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/rssitemtags/${id}`, {
        method: "DELETE",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error deleting RSS item tag with id ${id}:`, error);
    }
  }, []);

  return {
    getRSSItemTags,
    getRSSItemTagById,
    getRSSItemsByTagId,
    createRSSItemTag,
    deleteRSSItemTag,
  };
}
