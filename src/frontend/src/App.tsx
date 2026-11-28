import { BrowserRouter, Link, Route, Routes } from 'react-router';
import { AttendeesPage } from './features/attendees/AttendeesPage';
import { EventsList } from './features/events/EventsList';
import './App.css';

function App() {
  return (
    <BrowserRouter>
      <div className="app-container">
        <header className="app-header">
          <h1 className="app-title">Seating Planner</h1>
          <p className="app-subtitle">Plan who sits where at your events</p>
        </header>

        <main className="main-content">
          <Routes>
            <Route path="/" element={<EventsList />} />
            <Route path="/events/:eventId/attendees" element={<AttendeesPage />} />
            <Route
              path="*"
              element={
                <section className="card">
                  <h2 className="section-title">Page not found</h2>
                  <Link to="/">← All events</Link>
                </section>
              }
            />
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  );
}

export default App;
