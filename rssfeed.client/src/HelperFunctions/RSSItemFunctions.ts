import { apiFetch } from "./Api.ts";
import type RSSItem from "../Interfaces/RSSItemInterface.ts";

export default async function useRSSItemFunctions() {
  async function getRSSItems() {
    try {
      const response = await apiFetch(`/api/RSSItem`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }
  async function getRSSItemById(id: string) {
    try {
      const response = await apiFetch(`/api/RSSItem/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching feeds:", error);
    }
  }
  async function createRSSItem(rssItem: RSSItem) {
    try {
      const response = await apiFetch(`/api/RSSItem`, {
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
      const response = await apiFetch(`/api/RSSItem/${id}`, {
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
    createRSSItem,
    deleteRSSItem,
  };
}
