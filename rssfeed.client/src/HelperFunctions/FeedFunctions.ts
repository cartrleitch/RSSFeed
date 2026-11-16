import { apiFetch } from "./Api.ts";
import type Feed from "../Interfaces/FeedInterface.ts";
// const API_URL = import.meta.env.API_URL
export default function useFeedFunctions() {
  async function getFeeds() {
    try {
      const response = await apiFetch(`/api/Feed`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }

  async function getFeedById(id: string) {
    try {
      const response = await apiFetch(`/api/Feed/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching feed with id ${id}:`, error);
    }
  }

  async function getFeedItems(id: string) {
    try {
      const response = await apiFetch(`/api/Feed/${id}/RSSItems`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching feed with id ${id}:`, error);
    }
  }

  async function refreshFeed(id: string) {
    try {
      const response = await apiFetch(`/api/Feed/${id}/refresh`, {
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

  async function createFeed(feed: Feed) {
    try {
      const response = await apiFetch(`/api/Feed`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify(feed),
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
      const response = await apiFetch(`/api/Feed/${id}`, {
        method: "DELETE",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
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
