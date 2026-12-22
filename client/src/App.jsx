import { useEffect, useState } from 'react';
import { api } from './api';

const emptySubscriber = { firstName: '', lastName: '', email: '', hasConsented: false };
const emptyNewsletter = { title: '', subject: '', htmlContent: '<h1>Wooden Consulting Newsletter</h1><p>Welcome to our latest update.</p>' };

export default function App() {
  const [tab, setTab] = useState('Overview');
  const [dashboard, setDashboard] = useState({});
  const [subscribers, setSubscribers] = useState([]);
  const [newsletters, setNewsletters] = useState([]);
  const [subscriber, setSubscriber] = useState(emptySubscriber);
  const [newsletter, setNewsletter] = useState(emptyNewsletter);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  async function refresh() {
    try {
      const [d, s, n] = await Promise.all([api.dashboard(), api.subscribers(), api.newsletters()]);
      setDashboard(d); setSubscribers(s); setNewsletters(n); setError('');
    } catch (e) { setError(e.message); }
  }
  useEffect(() => { refresh(); }, []);

  async function addSubscriber(e) {
    e.preventDefault(); setMessage(''); setError('');
    try {
      await api.addSubscriber(subscriber);
      setSubscriber(emptySubscriber); setMessage('Subscriber saved.'); await refresh();
    } catch (e) { setError(e.message); }
  }
  async function addNewsletter(e) {
    e.preventDefault(); setMessage(''); setError('');
    try {
      await api.addNewsletter(newsletter);
      setNewsletter(emptyNewsletter); setMessage('Newsletter draft created.'); await refresh();
    } catch (e) { setError(e.message); }
  }
  async function publish(id) {
    setMessage(''); setError('');
    try {
      await api.publishNewsletter(id);
      setMessage('Newsletter published. Eligible subscribers have been queued.'); await refresh();
    } catch (e) { setError(e.message); }
  }
  async function toggleSubscriber(item) {
    try { await api.setSubscriberStatus(item.id, !item.isActive); await refresh(); }
    catch (e) { setError(e.message); }
  }

  const stats = [
    ['Total subscribers', dashboard.totalSubscribers ?? '—'],
    ['Active / opted-in', dashboard.activeSubscribers ?? '—'],
    ['Newsletters published', dashboard.publishedNewsletters ?? '—'],
    ['Queued deliveries', dashboard.queuedDeliveries ?? '—']
  ];

  return <div className="shell">
    <aside className="sidebar">
      <div className="brand"><div className="logo"></div><div><strong>WOODEN</strong><span><strong>CONSULTING</strong></span></div></div>
      <p className="side-label">WORKSPACE</p>
      {['Overview', 'Subscribers', 'Newsletters'].map(item =>
        <button key={item} className={`nav-item ${tab === item ? 'selected' : ''}`} onClick={() => setTab(item)}>
          <span>{item === 'Overview' ? '▦' : item === 'Subscribers' ? '♙' : '✉'}</span>{item}
        </button>)}
      <div className="sidebar-bottom"><span className="status-dot"></span> Newsletter platform</div>
    </aside>
    <main className="main">
      <header className="topbar"><div><span className="eyebrow">WOODEN CONSULTING / WORKSPACE</span><h1>{tab}</h1></div><button className="outline" onClick={refresh}>↻ Refresh</button></header>
      {error && <div className="alert error">{error}</div>}
      {message && <div className="alert success">{message}</div>}

      {tab === 'Overview' && <>
        <section className="welcome"><div><span className="eyebrow light">NEWSLETTER MANAGEMENT</span><h2>Build relationships.<br/>Share what matters.</h2><p>Manage your audience and publish updates from one workspace.</p></div><div className="welcome-icon">W</div></section>
        <section className="stats">{stats.map(([label, value]) => <article className="stat" key={label}><span>{label}</span><strong>{value}</strong><small>Current platform totals</small></article>)}</section>
        <section className="panel"><div className="panel-heading"><div><h3>Recent newsletters</h3><p>Your latest newsletter drafts and publications.</p></div><button className="primary" onClick={() => setTab('Newsletters')}>Manage newsletters</button></div><NewsletterTable items={newsletters.slice(0, 5)} onPublish={publish}/></section>
      </>}

      {tab === 'Subscribers' && <div className="columns">
        <section className="panel"><h3>Add a subscriber</h3><p className="muted">Only contacts with recorded consent are activated for newsletter delivery.</p>
          <form onSubmit={addSubscriber} className="form">
            <label>First name<input required value={subscriber.firstName} onChange={e => setSubscriber({...subscriber, firstName:e.target.value})}/></label>
            <label>Last name<input required value={subscriber.lastName} onChange={e => setSubscriber({...subscriber, lastName:e.target.value})}/></label>
            <label>Email address<input required type="email" value={subscriber.email} onChange={e => setSubscriber({...subscriber, email:e.target.value})}/></label>
            <label className="check"><input type="checkbox" checked={subscriber.hasConsented} onChange={e => setSubscriber({...subscriber, hasConsented:e.target.checked})}/> I confirm this contact has opted in to receive newsletters.</label>
            <button className="primary">Save subscriber</button>
          </form>
        </section>
        <section className="panel"><div className="panel-heading"><div><h3>Subscriber directory</h3><p>{subscribers.length} contacts</p></div></div>
          <div className="table-wrap"><table><thead><tr><th>Name</th><th>Email</th><th>Status</th><th></th></tr></thead><tbody>
            {subscribers.map(s => <tr key={s.id}><td>{s.firstName} {s.lastName}</td><td>{s.email}</td><td><span className={`pill ${s.isActive ? 'active' : 'inactive'}`}>{s.isActive ? 'Active' : 'Inactive'}</span></td><td><button className="text-button" onClick={() => toggleSubscriber(s)}>{s.isActive ? 'Deactivate' : 'Activate'}</button></td></tr>)}
            {!subscribers.length && <tr><td colSpan="4" className="empty">No subscribers yet.</td></tr>}
          </tbody></table></div>
        </section>
      </div>}

      {tab === 'Newsletters' && <div className="columns">
        <section className="panel"><h3>Create a newsletter</h3><p className="muted">Create a draft, then publish it to queue opted-in subscribers.</p>
          <form onSubmit={addNewsletter} className="form">
            <label>Internal title<input required value={newsletter.title} onChange={e => setNewsletter({...newsletter,title:e.target.value})}/></label>
            <label>Email subject<input required value={newsletter.subject} onChange={e => setNewsletter({...newsletter,subject:e.target.value})}/></label>
            <label>HTML content<textarea required rows="9" value={newsletter.htmlContent} onChange={e => setNewsletter({...newsletter,htmlContent:e.target.value})}/></label>
            <button className="primary">Save draft</button>
          </form>
        </section>
        <section className="panel"><div className="panel-heading"><div><h3>Newsletter library</h3><p>Drafts and published editions.</p></div></div><NewsletterTable items={newsletters} onPublish={publish}/></section>
      </div>}
      <footer>© {new Date().getFullYear()} Wooden Consulting · Newsletter Management</footer>
    </main>
  </div>;
}

function NewsletterTable({ items, onPublish }) {
  return <div className="table-wrap"><table><thead><tr><th>Newsletter</th><th>Created</th><th>Status</th><th>Action</th></tr></thead><tbody>
    {items.map(n => <tr key={n.id}><td><strong>{n.title}</strong><small className="subline">{n.subject}</small></td><td>{new Date(n.createdUtc).toLocaleDateString()}</td><td><span className={`pill ${n.status === 1 ? 'active' : 'draft'}`}>{n.status === 1 ? 'Published' : n.status === 2 ? 'Archived' : 'Draft'}</span></td><td>{n.status === 0 ? <button className="text-button" onClick={() => onPublish(n.id)}>Publish →</button> : '—'}</td></tr>)}
    {!items.length && <tr><td colSpan="4" className="empty">No newsletters yet.</td></tr>}
  </tbody></table></div>;
}
