import { apiFetch } from "./Api.ts";
import { useCallback } from "react";
import type RSSItem from "../Interfaces/RSSItemInterface.ts";
import type ISoloRSSItem from "../Interfaces/SoloRSSItemInterface.ts";

export default function useRSSItemFunctions() {
  const getRSSItems = useCallback(async () => {
    try {
      const response = await apiFetch(`/api/rssitems`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }, []);

  const getRSSItemById = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/rssitems/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }, []);

  const createSoloRSSItem = useCallback(async (soloRSSItem: ISoloRSSItem) => {
    try {
      const response = await apiFetch(`/api/rssitems/from-url`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify(soloRSSItem),
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }, []);

  async function createRSSItem(rssItem: RSSItem) {
    try {
      const response = await apiFetch(`/api/rssitems`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify(rssItem),
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }

  async function deleteRSSItem(id: string) {
    try {
      const response = await apiFetch(`/api/rssitems/${id}`, {
        method: "DELETE",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }

  return {
    getRSSItems,
    getRSSItemById,
    createSoloRSSItem,
    createRSSItem,
    deleteRSSItem,
  };
}
