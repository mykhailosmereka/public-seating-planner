export interface EventSummary {
  id: string;
  name: string;
}

export interface EventDetails {
  id: string;
  name: string;
}

/** Thrown when the server answers 404 (unknown event). */
export class NotFoundError extends Error {
  constructor(message = 'Not found') {
    super(message);
    this.name = 'NotFoundError';
  }
}

export async function fetchEvent(id: string, signal?: AbortSignal): Promise<EventDetails> {
  const response = await fetch(`/api/events/${encodeURIComponent(id)}`, {
    headers: { Accept: 'application/json' },
    signal,
  });

  if (response.status === 404) {
    throw new NotFoundError('Event not found');
  }

  if (!response.ok) {
    throw new Error(`Failed to load event (HTTP ${response.status})`);
  }

  return (await response.json()) as EventDetails;
}

export async function fetchEvents(signal?: AbortSignal): Promise<EventSummary[]> {
  const response = await fetch('/api/events', {
    headers: { Accept: 'application/json' },
    signal,
  });

  if (!response.ok) {
    throw new Error(`Failed to load events (HTTP ${response.status})`);
  }

  return (await response.json()) as EventSummary[];
}

export const EVENT_NAME_MIN_LENGTH = 3;
export const EVENT_NAME_MAX_LENGTH = 100;

/** Thrown when the server rejects a request with a 400 ValidationProblem. */
export class ValidationError extends Error {
  readonly errors: Record<string, string[]>;

  constructor(errors: Record<string, string[]>) {
    super(Object.values(errors).flat()[0] ?? 'Validation failed');
    this.name = 'ValidationError';
    this.errors = errors;
  }
}

export async function createEvent(name: string, signal?: AbortSignal): Promise<EventSummary> {
  const response = await fetch('/api/events', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ name }),
    signal,
  });

  if (response.status === 400) {
    const problem = (await response.json().catch(() => null)) as
      | { errors?: Record<string, string[]> }
      | null;
    throw new ValidationError(problem?.errors ?? {});
  }

  if (!response.ok) {
    throw new Error(`Failed to create event (HTTP ${response.status})`);
  }

  return (await response.json()) as EventSummary;
}
