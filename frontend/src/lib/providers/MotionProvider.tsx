'use client';

import { domAnimation, LazyMotion, MotionConfig, useReducedMotion } from 'motion/react';

/** One duration for everything, and none for customers who ask their device for less motion. */
export default function MotionProvider({ children }: { children: React.ReactNode }) {
  const isReduced = useReducedMotion();

  return (
    <LazyMotion features={domAnimation} strict>
      <MotionConfig reducedMotion="user" transition={{ duration: isReduced ? 0 : 0.18, ease: 'easeOut' }}>
        {children}
      </MotionConfig>
    </LazyMotion>
  );
}
