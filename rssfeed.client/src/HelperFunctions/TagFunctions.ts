import { apiFetch } from "./Api.ts";
import { useCallback } from "react";
export default function useTagFunctions() {
  const getTags = useCallback(async () => {
    try {
      const response = await apiFetch(`/api/tags`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error fetching tags:", error);
    }
  }, []);

  const getTagById = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/tags/${id}`);
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error(`Error fetching tag with id ${id}:`, error);
    }
  }, []);

  const createTag = useCallback(async (tagName: string) => {
    try {
      const response = await apiFetch(`/api/tags`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ name: tagName }),
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return response.json();
    } catch (error) {
      console.error("Error creating tag:", error);
    }
  }, []);

  const updateTag = useCallback(async (id: string, tagName: string) => {
    try {
      const response = await apiFetch(`/api/tags/${id}`, {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ name: tagName }),
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return true;
    } catch (error) {
      console.error(`Error updating tag with id ${id}:`, error);
      return false;
    }
  }, []);

  const deleteTag = useCallback(async (id: string) => {
    try {
      const response = await apiFetch(`/api/tags/${id}`, {
        method: "DELETE",
      });
      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }
      return true;
    } catch (error) {
      console.error(`Error deleting tag with id ${id}:`, error);
      return false;
    }
  }, []);

  return {
    getTags,
    getTagById,
    createTag,
    updateTag,
    deleteTag,
  };
}
