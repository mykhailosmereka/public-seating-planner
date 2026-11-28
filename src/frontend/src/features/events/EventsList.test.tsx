import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useParams } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { EventsList } from './EventsList';

const events = [
  { id: '01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255', name: 'Annual Company Dinner' },
  { id: '01a1ca7a-ae03-72b1-9141-826c4dc0602c', name: 'Charity Gala' },
];

function AttendeesRouteProbe() {
  const { eventId } = useParams();
  return <p>Attendees of {eventId}</p>;
}

function renderList() {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json(events)));
  render(
    <MemoryRouter initialEntries={['/']}>
      <Routes>
        <Route path="/" element={<EventsList />} />
        <Route path="/events/:eventId/attendees" element={<AttendeesRouteProbe />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('EventsList', () => {
  it('links every event to its attendees page', async () => {
    renderList();

    for (const event of events) {
      expect(await screen.findByRole('link', { name: event.name })).toHaveAttribute(
        'href',
        `/events/${event.id}/attendees`,
      );
    }
  });

  it('opens the attendees page when an event is clicked', async () => {
    const user = userEvent.setup();
    renderList();

    await user.click(await screen.findByRole('link', { name: 'Charity Gala' }));

    expect(screen.getByText(`Attendees of ${events[1].id}`)).toBeInTheDocument();
  });
});
