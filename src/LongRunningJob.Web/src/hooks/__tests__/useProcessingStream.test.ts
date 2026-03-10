import { describe, it, expect } from 'vitest';
import { reducer, initialState } from '../useProcessingStream';
import type { ProcessingState, ProcessingAction } from '../../types/processing';

describe('useProcessingStream reducer', () => {
  it('initialState is idle', () => {
    expect(initialState).toEqual({ status: 'idle' });
  });

  it('CONNECTING transitions idle to connecting', () => {
    const result = reducer(initialState, { type: 'CONNECTING' });
    expect(result).toEqual({ status: 'connecting' });
  });

  it('CONNECTED transitions connecting to idle', () => {
    const state: ProcessingState = { status: 'connecting' };
    const result = reducer(state, { type: 'CONNECTED' });
    expect(result).toEqual({ status: 'idle' });
  });

  it('CONNECTED transitions reconnecting to idle', () => {
    const state: ProcessingState = { status: 'reconnecting', result: 'abc', progress: 50, totalLength: 6 };
    const result = reducer(state, { type: 'CONNECTED' });
    expect(result).toEqual({ status: 'idle' });
  });

  it('CONNECTED is no-op during processing', () => {
    const state: ProcessingState = { status: 'processing', result: 'abc', progress: 50, jobId: 'j1', totalLength: 6 };
    const result = reducer(state, { type: 'CONNECTED' });
    expect(result).toBe(state);
  });

  it('JOB_STARTED transitions to processing', () => {
    const result = reducer(initialState, { type: 'JOB_STARTED', jobId: 'job-1' });
    expect(result).toEqual({
      status: 'processing',
      result: '',
      progress: 0,
      jobId: 'job-1',
      totalLength: 0,
    });
  });

  it('METADATA_RECEIVED updates totalLength', () => {
    const state: ProcessingState = { status: 'processing', result: '', progress: 0, jobId: 'j1', totalLength: 0 };
    const result = reducer(state, { type: 'METADATA_RECEIVED', totalLength: 100 });
    expect(result).toEqual({ ...state, totalLength: 100 });
  });

  it('METADATA_RECEIVED is no-op when not processing', () => {
    const result = reducer(initialState, { type: 'METADATA_RECEIVED', totalLength: 100 });
    expect(result).toBe(initialState);
  });

  it('CHAR_RECEIVED appends character to result', () => {
    const state: ProcessingState = { status: 'processing', result: 'ab', progress: 0, jobId: 'j1', totalLength: 5 };
    const result = reducer(state, { type: 'CHAR_RECEIVED', character: 'c', index: 2 });
    expect(result.status).toBe('processing');
    if (result.status === 'processing') {
      expect(result.result).toBe('abc');
    }
  });

  it('COMPLETED transitions processing to completed with result', () => {
    const state: ProcessingState = { status: 'processing', result: 'final', progress: 100, jobId: 'j1', totalLength: 5 };
    const result = reducer(state, { type: 'COMPLETED' });
    expect(result).toEqual({ status: 'completed', result: 'final' });
  });

  it('COMPLETED is no-op when not processing', () => {
    const result = reducer(initialState, { type: 'COMPLETED' });
    expect(result).toBe(initialState);
  });

  it('CANCELLED preserves partial result and chars received', () => {
    const state: ProcessingState = { status: 'processing', result: 'par', progress: 60, jobId: 'j1', totalLength: 5 };
    const result = reducer(state, { type: 'CANCELLED', charsReceived: 3 });
    expect(result).toEqual({ status: 'cancelled', result: 'par', charsReceived: 3 });
  });

  it('FAILED from processing preserves partial result', () => {
    const state: ProcessingState = { status: 'processing', result: 'par', progress: 60, jobId: 'j1', totalLength: 5 };
    const result = reducer(state, { type: 'FAILED', error: 'timeout' });
    expect(result).toEqual({ status: 'error', message: 'timeout', partialResult: 'par' });
  });

  it('FAILED from non-processing has no partial result', () => {
    const result = reducer(initialState, { type: 'FAILED', error: 'connection error' });
    expect(result).toEqual({ status: 'error', message: 'connection error' });
  });

  it('RECONNECTING from processing preserves result and progress', () => {
    const state: ProcessingState = { status: 'processing', result: 'abc', progress: 50, jobId: 'j1', totalLength: 6 };
    const result = reducer(state, { type: 'RECONNECTING' });
    expect(result).toEqual({ status: 'reconnecting', result: 'abc', progress: 50, totalLength: 6 });
  });

  it('RECONNECTING is no-op when idle', () => {
    const result = reducer(initialState, { type: 'RECONNECTING' });
    expect(result).toBe(initialState);
  });

  it('RECONNECTED transitions to idle', () => {
    const state: ProcessingState = { status: 'reconnecting', result: 'abc', progress: 50, totalLength: 6 };
    const result = reducer(state, { type: 'RECONNECTED' });
    expect(result).toEqual({ status: 'idle' });
  });

  it('CONNECTION_LOST_DURING_PROCESSING transitions to error with partial result', () => {
    const result = reducer(initialState, {
      type: 'CONNECTION_LOST_DURING_PROCESSING',
      partialResult: 'saved',
    });
    expect(result).toEqual({
      status: 'error',
      message: 'Connection lost. Your progress has been saved. Click Process to try again.',
      partialResult: 'saved',
    });
  });

  it('DISCONNECTED from processing transitions to error', () => {
    const state: ProcessingState = { status: 'processing', result: 'abc', progress: 50, jobId: 'j1', totalLength: 6 };
    const result = reducer(state, { type: 'DISCONNECTED' });
    expect(result).toEqual({
      status: 'error',
      message: 'Connection lost. Please refresh the page.',
      partialResult: 'abc',
    });
  });

  it('DISCONNECTED from idle is no-op', () => {
    const result = reducer(initialState, { type: 'DISCONNECTED' });
    expect(result).toBe(initialState);
  });

  it('RESET from any state returns to idle', () => {
    const states: ProcessingState[] = [
      { status: 'completed', result: 'done' },
      { status: 'cancelled', result: 'part', charsReceived: 5 },
      { status: 'error', message: 'oops' },
    ];
    for (const state of states) {
      expect(reducer(state, { type: 'RESET' })).toEqual({ status: 'idle' });
    }
  });
});
