import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it, vi } from "vitest";
import NavBar from "./NavBar";

it("reports the selected feed", async () => {
  const onSelect = vi.fn();
  render(
    <NavBar
      feeds={[{ id: 7, title: "CreepCast", link: "x" }]}
      selectedFeedId={null}
      onSelect={onSelect}
    />,
  );
  await userEvent.click(screen.getByRole("button", { name: /creepcast/i }));
  expect(onSelect).toHaveBeenCalledWith(7);
});
