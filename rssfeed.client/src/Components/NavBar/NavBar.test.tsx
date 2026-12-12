import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";
import { MemoryRouter } from "react-router";
import { afterEach } from "vitest";
import { cleanup } from "@testing-library/react";

import NavBar from "./NavBar";

afterEach(() => {
  cleanup();
});

it("links to the feed's page", () => {
  render(
    <MemoryRouter>
      <NavBar feeds={[{ id: 7, title: "CreepCast", link: "x" }]} tags={[]} />
    </MemoryRouter>,
  );
  expect(screen.getByRole("link", { name: /creepcast/i })).toHaveAttribute(
    "href",
    "/feeds/7",
  );
});

it("marks Manage Feeds active on its route", () => {
  render(
    <MemoryRouter initialEntries={["/manage-feeds"]}>
      <NavBar feeds={[]} tags={[]} />{" "}
    </MemoryRouter>,
  );
  expect(screen.getByRole("link", { name: "Manage Feeds" })).toHaveClass(
    "active",
  );
  expect(screen.getByRole("link", { name: "Home" })).not.toHaveClass("active");
});
