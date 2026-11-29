import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { AttendeesList } from '../features/attendees/AttendeesList';
import { fetchEvent, NotFoundError, type EventDetails } from '../features/events/api';
import './EventDetailsPage.css';

/** Result of the latest request; `key` identifies which request it belongs to. */
interface Loaded<T> {
  key: string;
  data?: T;
  error?: unknown;
}

/**
 * The event details screen. A page composes features: it loads the event (Events) and hosts
 * the attendee list (Attendees), so the features never import each other.
 */
export function EventDetailsPage() {
  const { eventId = '' } = useParams();

  // Bumping this re-runs the event fetch (used by "Try again").
  const [reloadToken, setReloadToken] = useState(0);
  const eventKey = `${eventId}|${reloadToken}`;
  const [eventState, setEventState] = useState<Loaded<EventDetails>>({ key: '' });

  useEffect(() => {
    const controller = new AbortController();
    fetchEvent(eventId, controller.signal)
      .then((data) => setEventState({ key: eventKey, data }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setEventState({ key: eventKey, error });
      });
    return () => controller.abort();
  }, [eventId, eventKey]);

  const event = eventState.data;
  const error = eventState.error;

  if (error instanceof NotFoundError) {
    return (
      <section className="card event-details" aria-labelledby="event-heading">
        <BackLink />
        <h2 id="event-heading" className="section-title">
          Event not found
        </h2>
        <p className="event-details-empty">This event does not exist or has been removed.</p>
      </section>
    );
  }

  return (
    <section className="card event-details" aria-labelledby="event-heading">
      <BackLink />

      <div className="section-header">
        <h2 id="event-heading" className="section-title">
          {event ? event.name : 'Event'}
        </h2>
      </div>

      {error !== undefined && (
        <div className="error-message event-details-error" role="alert">
          <span>{error instanceof Error ? error.message : 'Failed to load the event'}</span>
          <button
            className="refresh-button"
            type="button"
            onClick={() => setReloadToken((token) => token + 1)}
          >
            Try again
          </button>
        </div>
      )}

      <AttendeesList eventId={eventId} />
    </section>
  );
}

function BackLink() {
  return (
    <Link to="/" className="event-details-back-link">
      ← All events
    </Link>
  );
}
