const request = async (path, options = {}) => {
  const response = await fetch(`/api/${path}`, {
    ...options,
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new Error(body.message || `Request failed (${response.status})`);
  }
  if (response.status === 204) return null;
  return response.json();
};

export const api = {
  dashboard: () => request('dashboard'),
  subscribers: () => request('subscribers'),
  addSubscriber: data => request('subscribers', { method: 'POST', body: JSON.stringify(data) }),
  setSubscriberStatus: (id, isActive) =>
    request(`subscribers/${id}/status`, { method: 'PATCH', body: JSON.stringify({ isActive }) }),
  newsletters: () => request('newsletters'),
  addNewsletter: data => request('newsletters', { method: 'POST', body: JSON.stringify(data) }),
  publishNewsletter: id => request(`newsletters/${id}/publish`, { method: 'POST' })
};
