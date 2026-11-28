import { NotFoundError } from '../events/api';

export type AttendeeSortBy = 'createdOn' | 'fullName';
export type SortDirection = 'asc' | 'desc';

/** The UI always shows this many attendees per page (the server caps pageSize at 100). */
export const ATTENDEES_PAGE_SIZE = 25;

export interface Attendee {
  id: string;
  fullName: string;
  /** ISO 8601 timestamp in UTC. */
  createdOn: string;
}

/** One page of attendees. page, pageSize, sortBy and sortDirection are the effective values the server used. */
export interface AttendeesPage {
  items: Attendee[];
  page: number;
  pageSize: number;
  totalCount: number;
  sortBy: AttendeeSortBy;
  sortDirection: SortDirection;
}

/**
 * Raw values (typically straight from the URL). The server clamps anything invalid,
 * so they are passed through unchanged.
 */
export interface AttendeesQuery {
  page?: string | null;
  sortBy?: string | null;
  sortDirection?: string | null;
}

export async function fetchAttendees(
  eventId: string,
  query: AttendeesQuery,
  signal?: AbortSignal,
): Promise<AttendeesPage> {
  const params = new URLSearchParams({ pageSize: String(ATTENDEES_PAGE_SIZE) });
  if (query.page != null) params.set('page', query.page);
  if (query.sortBy != null) params.set('sortBy', query.sortBy);
  if (query.sortDirection != null) params.set('sortDirection', query.sortDirection);

  const response = await fetch(`/api/events/${encodeURIComponent(eventId)}/attendees?${params}`, {
    headers: { Accept: 'application/json' },
    signal,
  });

  if (response.status === 404) {
    throw new NotFoundError('Event not found');
  }

  if (!response.ok) {
    throw new Error(`Failed to load attendees (HTTP ${response.status})`);
  }

  return (await response.json()) as AttendeesPage;
}
