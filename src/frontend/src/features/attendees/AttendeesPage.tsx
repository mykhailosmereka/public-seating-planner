import { useEffect, useState } from 'react';
import { Link, useParams, useSearchParams } from 'react-router';
import { fetchEvent, NotFoundError, type EventDetails } from '../events/api';
import {
  fetchAttendees,
  type AttendeeSortBy,
  type AttendeesPage as AttendeesPageData,
  type SortDirection,
} from './api';
import './AttendeesPage.css';

/** Result of the latest request; `key` identifies which request it belongs to. */
interface Loaded<T> {
  key: string;
  data?: T;
  error?: unknown;
}

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' });

const columns: { sortBy: AttendeeSortBy; label: string }[] = [
  { sortBy: 'fullName', label: 'Full name' },
  { sortBy: 'createdOn', label: 'Added on' },
];

export function AttendeesPage() {
  const { eventId = '' } = useParams();
  const [searchParams, setSearchParams] = useSearchParams();
  const rawPage = searchParams.get('page');
  const rawSortBy = searchParams.get('sortBy');
  const rawSortDirection = searchParams.get('sortDirection');

  // Bumping this re-runs both fetches (used by "Try again").
  const [reloadToken, setReloadToken] = useState(0);

  const eventKey = `${eventId}|${reloadToken}`;
  const [eventState, setEventState] = useState<Loaded<EventDetails>>({ key: '' });

  const attendeesKey = `${eventId}|${rawPage}|${rawSortBy}|${rawSortDirection}|${reloadToken}`;
  const [attendeesState, setAttendeesState] = useState<Loaded<AttendeesPageData>>({ key: '' });

  useEffect(() => {
    const controller = new AbortController();
    fetchEvent(eventId, controller.signal)
      .then((data) => setEventState({ key: eventKey, data }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setEventState({ key: eventKey, error });
      });
    return () => controller.abort();
  }, [eventId, eventKey]);

  useEffect(() => {
    const controller = new AbortController();
    fetchAttendees(
      eventId,
      { page: rawPage, sortBy: rawSortBy, sortDirection: rawSortDirection },
      controller.signal,
    )
      .then((data) => setAttendeesState({ key: attendeesKey, data }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setAttendeesState({ key: attendeesKey, error });
      });
    return () => controller.abort();
  }, [eventId, rawPage, rawSortBy, rawSortDirection, attendeesKey]);

  const attendeesLoading = attendeesState.key !== attendeesKey;
  const event = eventState.data;
  // Keep showing the previous page while the next one loads, so the table does not jump.
  const page = attendeesState.data;
  const errors = [eventState.error, attendeesState.error].filter((e) => e !== undefined);
  const notFound = errors.some((e) => e instanceof NotFoundError);
  const error = notFound ? undefined : errors[0];

  const retry = () => setReloadToken((token) => token + 1);

  const goToPage = (pageNumber: number) => {
    const next = new URLSearchParams(searchParams);
    if (pageNumber <= 1) next.delete('page');
    else next.set('page', String(pageNumber));
    setSearchParams(next);
  };

  const sortBy = (column: AttendeeSortBy) => {
    const direction: SortDirection =
      page?.sortBy === column && page.sortDirection === 'asc' ? 'desc' : 'asc';
    const next = new URLSearchParams(searchParams);
    next.set('sortBy', column);
    next.set('sortDirection', direction);
    next.delete('page');
    setSearchParams(next);
  };

  if (notFound) {
    return (
      <section className="card attendees-section" aria-labelledby="attendees-heading">
        <BackLink />
        <h2 id="attendees-heading" className="section-title">
          Event not found
        </h2>
        <p className="attendees-empty">This event does not exist or has been removed.</p>
      </section>
    );
  }

  const totalPages = page ? Math.max(1, Math.ceil(page.totalCount / page.pageSize)) : 1;

  return (
    <section className="card attendees-section" aria-labelledby="attendees-heading">
      <BackLink />

      <div className="section-header">
        <h2 id="attendees-heading" className="section-title">
          {event ? event.name : 'Attendees'}
        </h2>
        {page && <span className="attendees-subtitle">Attendees</span>}
      </div>

      {error !== undefined && (
        <div className="error-message attendees-error" role="alert">
          <span>{error instanceof Error ? error.message : 'Failed to load attendees'}</span>
          <button className="refresh-button" type="button" onClick={retry}>
            Try again
          </button>
        </div>
      )}

      {!page && attendeesLoading && error === undefined && (
        <div className="loading-skeleton" role="status" aria-live="polite">
          {[0, 1, 2].map((i) => (
            <div key={i} className="skeleton-row" aria-hidden="true" />
          ))}
          <span className="visually-hidden">Loading attendees…</span>
        </div>
      )}

      {page && page.totalCount === 0 && <p className="attendees-empty">No attendees yet.</p>}

      {page && page.totalCount > 0 && (
        <>
          <table className="attendees-table" aria-busy={attendeesLoading}>
            <thead>
              <tr>
                {columns.map((column) => {
                  const active = page.sortBy === column.sortBy;
                  const ariaSort = active
                    ? page.sortDirection === 'asc'
                      ? 'ascending'
                      : 'descending'
                    : 'none';
                  return (
                    <th key={column.sortBy} scope="col" aria-sort={ariaSort}>
                      <button
                        type="button"
                        className="attendees-sort-button"
                        onClick={() => sortBy(column.sortBy)}
                      >
                        {column.label}
                        <span className="attendees-sort-indicator" aria-hidden="true">
                          {active ? (page.sortDirection === 'asc' ? '▲' : '▼') : ''}
                        </span>
                      </button>
                    </th>
                  );
                })}
              </tr>
            </thead>
            <tbody>
              {page.items.map((attendee) => (
                <tr key={attendee.id}>
                  <td className="attendees-name">{attendee.fullName}</td>
                  <td>
                    <time dateTime={attendee.createdOn}>
                      {dateFormat.format(new Date(attendee.createdOn))}
                    </time>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          {page.items.length === 0 && (
            <p className="attendees-empty">
              No attendees on this page.{' '}
              <button type="button" className="attendees-link-button" onClick={() => goToPage(1)}>
                Go to the first page
              </button>
            </p>
          )}

          <nav className="attendees-pager" aria-label="Attendees pages">
            <button
              type="button"
              className="refresh-button"
              onClick={() => goToPage(page.page - 1)}
              disabled={page.page <= 1 || attendeesLoading}
            >
              Previous
            </button>
            <span className="attendees-page-info">
              Page {page.page} of {totalPages} · {page.totalCount}{' '}
              {page.totalCount === 1 ? 'attendee' : 'attendees'}
            </span>
            <button
              type="button"
              className="refresh-button"
              onClick={() => goToPage(page.page + 1)}
              disabled={page.page >= totalPages || attendeesLoading}
            >
              Next
            </button>
          </nav>
        </>
      )}
    </section>
  );
}

function BackLink() {
  return (
    <Link to="/" className="attendees-back-link">
      ← All events
    </Link>
  );
}
