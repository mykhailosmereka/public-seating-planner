import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { EventDetailsPage } from './EventDetailsPage';

const EVENT_ID = '01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255';

/** A fake backend: answers GET /api/events/{id} and GET /api/attendees?eventId={id}. */
function stubServer({ eventStatus = 200, totalCount = 2 } = {}) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
    const url = new URL(String(input), 'http://localhost');

    if (url.pathname === `/api/events/${EVENT_ID}`) {
      return eventStatus === 200
        ? Response.json({ id: EVENT_ID, name: 'Annual Company Dinner' })
        : new Response(null, { status: eventStatus });
    }

    if (url.pathname === '/api/attendees' && url.searchParams.get('eventId') === EVENT_ID) {
      const items = Array.from({ length: totalCount }, (_, i) => ({
        id: `attendee-${i}`,
        fullName: `Attendee ${i}`,
        createdOn: new Date(Date.UTC(2026, 8, 1, 8, i)).toISOString(),
      }));
      return Response.json({
        items,
        page: 1,
        pageSize: 25,
        totalCount,
        sortBy: 'createdOn',
        sortDirection: 'asc',
      });
    }

    return new Response(null, { status: 404 });
  });

  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function eventRequests(fetchMock: ReturnType<typeof stubServer>) {
  return fetchMock.mock.calls.filter(([input]) =>
    new URL(String(input), 'http://localhost').pathname.startsWith('/api/events/'),
  );
}

function renderPage() {
  return render(
    <MemoryRouter initialEntries={[`/events/${EVENT_ID}`]}>
      <Routes>
        <Route path="/events/:eventId" element={<EventDetailsPage />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('EventDetailsPage', () => {
  it('shows a placeholder title and loading attendees while the requests are in flight', () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(() => new Promise<Response>(() => {})),
    );

    renderPage();

    expect(screen.getByRole('heading', { level: 2, name: 'Event' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Loading attendees…');
  });

  it('renders the event name with its attendee list and a link back to all events', async () => {
    stubServer({ totalCount: 2 });

    renderPage();

    expect(
      await screen.findByRole('heading', { level: 2, name: 'Annual Company Dinner' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 3, name: 'Attendees' })).toBeInTheDocument();
    expect(await screen.findByText('Page 1 of 1 · 2 attendees')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '← All events' })).toHaveAttribute('href', '/');
  });

  it('shows the attendees empty state for an event with no attendees', async () => {
    stubServer({ totalCount: 0 });

    renderPage();

    expect(await screen.findByText('No attendees yet.')).toBeInTheDocument();
  });

  it('shows "Event not found" without the attendee list when the event does not exist', async () => {
    // The attendees API has no notion of a missing event and answers with an empty page.
    stubServer({ eventStatus: 404, totalCount: 0 });

    renderPage();

    expect(await screen.findByRole('heading', { name: 'Event not found' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Attendees' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: '← All events' })).toHaveAttribute('href', '/');
  });

  it('shows an error alert with a retry button when the event fails to load', async () => {
    const fetchMock = stubServer({ eventStatus: 500 });
    const user = userEvent.setup();

    renderPage();

    expect(await screen.findByRole('alert')).toHaveTextContent('Failed to load event (HTTP 500)');
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    await waitFor(() => expect(eventRequests(fetchMock)).toHaveLength(2));
  });

  it('aborts the event and attendees requests when unmounted', () => {
    const fetchMock = vi.fn<typeof fetch>(() => new Promise<Response>(() => {}));
    vi.stubGlobal('fetch', fetchMock);
    const { unmount } = renderPage();

    unmount();

    expect(fetchMock).toHaveBeenCalledTimes(2);
    for (const [, init] of fetchMock.mock.calls) {
      expect(init?.signal?.aborted).toBe(true);
    }
  });
});
