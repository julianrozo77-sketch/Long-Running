import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ProcessingForm } from '../ProcessingForm';
import type { ProcessingState } from '../../types/processing';

const idle: ProcessingState = { status: 'idle' };
const processing: ProcessingState = {
  status: 'processing',
  result: '',
  progress: 0,
  jobId: 'job-1',
};

const noop = () => {};

describe('ProcessingForm', () => {
  it('disables Process button when input is empty', () => {
    render(
      <ProcessingForm state={idle} onProcess={noop} onCancel={noop} onReset={noop} />
    );
    expect(screen.getByRole('button', { name: 'Process' })).toBeDisabled();
  });

  it('enables Process button when input has text', async () => {
    const user = userEvent.setup();
    render(
      <ProcessingForm state={idle} onProcess={noop} onCancel={noop} onReset={noop} />
    );
    await user.type(screen.getByLabelText('Input Text'), 'hello');
    expect(screen.getByRole('button', { name: 'Process' })).toBeEnabled();
  });

  it('disables input and Process during processing', () => {
    render(
      <ProcessingForm state={processing} onProcess={noop} onCancel={noop} onReset={noop} />
    );
    expect(screen.getByLabelText('Input Text')).toBeDisabled();
    expect(screen.queryByRole('button', { name: 'Process' })).toBeDisabled();
  });

  it('shows Cancel button during processing', () => {
    render(
      <ProcessingForm state={processing} onProcess={noop} onCancel={noop} onReset={noop} />
    );
    expect(screen.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
  });

  it('hides Cancel button when idle', () => {
    render(
      <ProcessingForm state={idle} onProcess={noop} onCancel={noop} onReset={noop} />
    );
    expect(screen.queryByRole('button', { name: 'Cancel' })).toBeNull();
  });

  it('cancel guard disables after click', async () => {
    const user = userEvent.setup();
    const onCancel = vi.fn();
    render(
      <ProcessingForm state={processing} onProcess={noop} onCancel={onCancel} onReset={noop} />
    );
    const cancelBtn = screen.getByRole('button', { name: 'Cancel' });
    await user.click(cancelBtn);
    expect(onCancel).toHaveBeenCalledOnce();
    expect(screen.getByRole('button', { name: 'Cancelling...' })).toBeDisabled();
  });
});
