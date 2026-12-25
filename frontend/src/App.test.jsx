import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import App from './App';

describe('IntelliSched Dashboard', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it('renders login form when unauthenticated and validates empty submission', async () => {
    render(<App />);
    expect(screen.getByText('IntelliSched')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /sign in/i }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Username and password are required.');
  });

  it('renders dashboard tabs and overview metrics when authenticated', async () => {
    localStorage.setItem('intellisched_token', 'test-jwt-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({
        totalJobs: 12,
        pendingJobs: 3,
        scheduledJobs: 2,
        runningJobs: 1,
        completedJobs: 5,
        failedJobs: 1,
        averageResourceUtilization: 84.5,
        totalDeadlineMisses: 1,
        algorithmComparisons: []
      })
    });

    render(<App />);
    expect(await screen.findByText('System Overview')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('12')).toBeInTheDocument());
    expect(screen.getByText('84.5%')).toBeInTheDocument();
  });

  it('surfaces backend error states cleanly', async () => {
    localStorage.setItem('intellisched_token', 'test-jwt-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 500,
      text: async () => JSON.stringify({ code: 'INTERNAL_ERROR', message: 'Database unavailable' })
    });

    render(<App />);
    expect(await screen.findByRole('alert')).toHaveTextContent('Database unavailable');
  });

  it('logs out automatically on 401 unauthorized response', async () => {
    localStorage.setItem('intellisched_token', 'expired-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 401,
      text: async () => JSON.stringify({ code: 'UNAUTHORIZED', message: 'Token expired' })
    });

    render(<App />);
    expect(await screen.findByRole('button', { name: /sign in/i })).toBeInTheDocument();
    expect(localStorage.getItem('intellisched_token')).toBeNull();
  });

  it('renders scheduling preview items and publish action', async () => {
    localStorage.setItem('intellisched_token', 'test-jwt-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn()
      .mockResolvedValueOnce({
        ok: true,
        status: 200,
        text: async () => JSON.stringify({ totalJobs: 1, pendingJobs: 1, scheduledJobs: 0, runningJobs: 0, completedJobs: 0, failedJobs: 0, averageResourceUtilization: 0, totalDeadlineMisses: 0, algorithmComparisons: [] })
      })
      .mockResolvedValueOnce({
        ok: true,
        status: 200,
        text: async () => JSON.stringify([{
          id: 'sched-1',
          name: 'SJF Preview',
          algorithm: 1,
          timeQuantum: 4,
          status: 1,
          averageWaitingTime: 2.0,
          averageTurnaroundTime: 7.0,
          makespan: 10,
          deadlineMisses: 0,
          items: [{ id: 'item-1', jobId: '11111111-1111-1111-1111-111111111111', resourceId: null, startTime: 0, endTime: 5, waitingTime: 0, deadlineMissed: false }]
        }])
      });

    render(<App />);
    fireEvent.click(screen.getByRole('button', { name: /scheduling/i }));
    expect(await screen.findByText('SJF Preview')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /publish schedule/i })).toBeInTheDocument();
  });
});
