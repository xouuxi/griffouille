import { useEffect, useMemo, useRef, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { request } from './bridge'
import type { CatStyle } from './types'

export function useDebounced<T>(value: T, ms: number): T {
  const [v, setV] = useState(value)
  useEffect(() => {
    const t = setTimeout(() => setV(value), ms)
    return () => clearTimeout(t)
  }, [value, ms])
  return v
}

/** Calls `fn` at most once every `ms`, and once more at the end, so a slider drag stays smooth without losing its last value. */
export function useThrottled<A extends unknown[]>(fn: (...a: A) => void, ms: number) {
  const last = useRef(0)
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const latest = useRef(fn)
  latest.current = fn
  useEffect(() => () => { if (timer.current) clearTimeout(timer.current) }, [])
  return useMemo(
    () => (...a: A) => {
      const run = () => { last.current = Date.now(); latest.current(...a) }
      const wait = ms - (Date.now() - last.current)
      if (timer.current) clearTimeout(timer.current)
      if (wait <= 0) run()
      else timer.current = setTimeout(run, wait)
    },
    [ms],
  )
}

const strip = ({ id: _id, name: _name, word: _word, ...rest }: CatStyle) => rest

/** A picture of a character, drawn by the Windows app. Cached, and it keeps the old picture while a new one is drawn. */
export function useThumb(style: CatStyle, kind: 'body' | 'head' = 'body', delay = 220) {
  const s = useDebounced(style, delay)
  const key = JSON.stringify(strip(s))
  const q = useQuery({
    queryKey: ['thumb', kind, key],
    queryFn: () => request<string>('thumb', { style: s, kind }),
    staleTime: Infinity,
    gcTime: 10 * 60_000,
    placeholderData: keepPreviousData,
  })
  return q.data
}
