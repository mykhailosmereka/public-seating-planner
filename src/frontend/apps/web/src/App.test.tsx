import { render, screen } from "@testing-library/react"
import { describe, expect, it } from "vitest"

import { App } from "./App.tsx"

describe("App", () => {
  it("renders the start page", () => {
    render(<App />)

    expect(
      screen.getByRole("heading", { name: "Project ready!" })
    ).toBeInTheDocument()
  })
})
