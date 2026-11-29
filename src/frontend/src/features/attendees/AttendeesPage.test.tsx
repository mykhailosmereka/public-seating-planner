import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { AttendeesPage } from './AttendeesPage';

const EVENT_ID = '01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255';
const PAGE_SIZE = 25;

interface FakeServerOptions {
  totalCount?: number;
  eventStatus?: number;
  attendeesStatus?: number;
}

/**
 * A fake backend: answers GET /api/events/{id} and GET /api/attendees?eventId={id},
 * clamping query values the same way the real endpoint does.
 */
function stubServer({ totalCount = 60, eventStatus = 200, attendeesStatus = 200 }: FakeServerOptions = {}) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
    const url = new URL(String(input), 'http://localhost');

    if (url.pathname === `/api/events/${EVENT_ID}`) {
      return eventStatus === 200
        ? Response.json({ id: EVENT_ID, name: 'Annual Company Dinner' })
        : new Response(null, { status: eventStatus });
    }

    if (url.pathname === '/api/attendees' && url.searchParams.get('eventId') === EVENT_ID) {
      if (attendeesStatus !== 200) return new Response(null, { status: attendeesStatus });

      const requestedPage = Number(url.searchParams.get('page'));
      const page = Number.isInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;
      const sortBy = url.searchParams.get('sortBy') === 'fullName' ? 'fullName' : 'createdOn';
      const sortDirection = url.searchParams.get('sortDirection') === 'desc' ? 'desc' : 'asc';
      const start = (page - 1) * PAGE_SIZE;
      const count = Math.max(0, Math.min(PAGE_SIZE, totalCount - start));
      const items = Array.from({ length: count }, (_, i) => ({
        id: `attendee-${start + i}`,
        fullName: `Attendee ${String(start + i).padStart(2, '0')}`,
        createdOn: new Date(Date.UTC(2026, 8, 1, 8, start + i)).toISOString(),
      }));

      return Response.json({ items, page, pageSize: PAGE_SIZE, totalCount, sortBy, sortDirection });
    }

    return new Response(null, { status: 404 });
  });

  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function attendeeRequests(fetchMock: ReturnType<typeof stubServer>) {
  return fetchMock.mock.calls
    .map(([input]) => new URL(String(input), 'http://localhost'))
    .filter((url) => url.pathname === '/api/attendees');
}

function LocationDisplay() {
  const location = useLocation();
  return <div data-testid="location">{location.pathname + location.search}</div>;
}

function renderPage(path = `/events/${EVENT_ID}/attendees`) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/events/:eventId/attendees" element={<AttendeesPage />} />
        <Route path="/" element={<p>Events home</p>} />
      </Routes>
      <LocationDisplay />
    </MemoryRouter>,
  );
}

const location = () => screen.getByTestId('location').textContent ?? '';

describe('AttendeesPage', () => {
  it('shows a loading skeleton while attendees load', () => {
    vi.stubGlobal('fetch', vi.fn(() => new Promise<Response>(() => {})));

    renderPage();

    expect(screen.getByRole('status')).toHaveTextContent('Loading attendees…');
  });

  it('renders the event name, the first page of attendees and the page summary', async () => {
    stubServer({ totalCount: 60 });

    renderPage();

    expect(await screen.findByRole('heading', { name: 'Annual Company Dinner' })).toBeInTheDocument();
    expect(await screen.findByText('Page 1 of 3 · 60 attendees')).toBeInTheDocument();
    const rows = within(screen.getByRole('table')).getAllByRole('row');
    expect(rows).toHaveLength(1 + PAGE_SIZE);
    expect(rows[1]).toHaveTextContent('Attendee 00');
  });

  it('shows an empty state when the event has no attendees', async () => {
    stubServer({ totalCount: 0 });

    renderPage();

    expect(await screen.findByText('No attendees yet.')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('shows "Event not found" with a link back when the event does not exist', async () => {
    // The attendees API has no notion of a missing event and answers with an empty page.
    stubServer({ eventStatus: 404, totalCount: 0 });

    renderPage();

    expect(await screen.findByRole('heading', { name: 'Event not found' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '← All events' })).toHaveAttribute('href', '/');
  });

  it('shows an error alert with a retry button when the server fails', async () => {
    const fetchMock = stubServer({ attendeesStatus: 500 });
    const user = userEvent.setup();

    renderPage();

    expect(await screen.findByRole('alert')).toHaveTextContent('Failed to load attendees (HTTP 500)');
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    await waitFor(() => expect(attendeeRequests(fetchMock)).toHaveLength(2));
  });

  it('sorts by full name ascending, then descending, resetting to the first page', async () => {
    const fetchMock = stubServer();
    const user = userEvent.setup();
    renderPage(`/events/${EVENT_ID}/attendees?page=2`);
    await screen.findByText('Page 2 of 3 · 60 attendees');

    await user.click(screen.getByRole('button', { name: /Full name/ }));

    expect(location()).toBe(`/events/${EVENT_ID}/attendees?sortBy=fullName&sortDirection=asc`);
    await waitFor(() =>
      expect(screen.getByRole('columnheader', { name: /Full name/ })).toHaveAttribute('aria-sort', 'ascending'),
    );
    const requests = attendeeRequests(fetchMock);
    const lastRequest = requests[requests.length - 1];
    expect(lastRequest.searchParams.get('sortBy')).toBe('fullName');
    expect(lastRequest.searchParams.get('sortDirection')).toBe('asc');
    expect(lastRequest.searchParams.has('page')).toBe(false);

    await user.click(screen.getByRole('button', { name: /Full name/ }));

    expect(location()).toBe(`/events/${EVENT_ID}/attendees?sortBy=fullName&sortDirection=desc`);
    await waitFor(() =>
      expect(screen.getByRole('columnheader', { name: /Full name/ })).toHaveAttribute('aria-sort', 'descending'),
    );
  });

  it('pages with Next and Previous and disables them at the bounds', async () => {
    stubServer({ totalCount: 60 });
    const user = userEvent.setup();
    renderPage();
    await screen.findByText('Page 1 of 3 · 60 attendees');
    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled();

    await user.click(screen.getByRole('button', { name: 'Next' }));
    await screen.findByText('Page 2 of 3 · 60 attendees');
    expect(location()).toBe(`/events/${EVENT_ID}/attendees?page=2`);
    expect(screen.getByRole('button', { name: 'Previous' })).toBeEnabled();

    await user.click(screen.getByRole('button', { name: 'Next' }));
    await screen.findByText('Page 3 of 3 · 60 attendees');
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled();
    expect(within(screen.getByRole('table')).getAllByRole('row')).toHaveLength(1 + 10);

    await user.click(screen.getByRole('button', { name: 'Previous' }));
    await screen.findByText('Page 2 of 3 · 60 attendees');
  });

  it('sends URL values unchanged and shows the effective values the server returns', async () => {
    const fetchMock = stubServer({ totalCount: 60 });

    renderPage(`/events/${EVENT_ID}/attendees?page=abc&sortBy=bogus&sortDirection=sideways`);

    await screen.findByText('Page 1 of 3 · 60 attendees');
    const request = attendeeRequests(fetchMock)[0];
    expect(request.searchParams.get('page')).toBe('abc');
    expect(request.searchParams.get('sortBy')).toBe('bogus');
    expect(request.searchParams.get('sortDirection')).toBe('sideways');
    expect(request.searchParams.get('pageSize')).toBe(String(PAGE_SIZE));
    expect(screen.getByRole('columnheader', { name: /Added on/ })).toHaveAttribute('aria-sort', 'ascending');
  });

  it('offers a link to the first page when the page is past the end', async () => {
    stubServer({ totalCount: 60 });
    const user = userEvent.setup();
    renderPage(`/events/${EVENT_ID}/attendees?page=9`);
    await screen.findByText('No attendees on this page.', { exact: false });

    await user.click(screen.getByRole('button', { name: 'Go to the first page' }));

    expect(location()).toBe(`/events/${EVENT_ID}/attendees`);
    await screen.findByText('Page 1 of 3 · 60 attendees');
  });

  it('aborts in-flight requests when unmounted', () => {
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
