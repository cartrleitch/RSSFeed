import { apiFetch } from "./Api.ts";
import { useCallback } from "react";
export default function useFeedFunctions() {
  const getFeeds = useCallback(async () => {
    try {
      const response = await apiFetch(`/api/feeds`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }, []);

  const getFeedById = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/feeds/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching feed with id ${id}:`, error);
    }
  }, []);

  const getFeedItems = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/feeds/${id}/rssitems`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching feed with id ${id}:`, error);
    }
  }, []);

  async function refreshFeed(id: string) {
    try {
      const response = await apiFetch(`/api/feeds/${id}/refresh`, {
        method: "POST",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error refreshing feed with id ${id}:`, error);
    }
  }

  async function createFeed(feedLink: string) {
    try {
      const response = await apiFetch(`/api/feeds`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ link: feedLink }),
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error creating feed:`, error);
    }
  }

  async function deleteFeed(id: string) {
    try {
      const response = await apiFetch(`/api/feeds/${id}`, {
        method: "DELETE",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return true;
    } catch (error) {
      return false;
      console.error(`Error fetching feed with id ${id}:`, error);
    }
  }

  return {
    getFeeds,
    getFeedById,
    getFeedItems,
    refreshFeed,
    createFeed,
    deleteFeed,
  };
}
