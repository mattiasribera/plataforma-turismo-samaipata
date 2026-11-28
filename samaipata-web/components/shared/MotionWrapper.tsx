'use client';

import { motion, type Target, type Transition } from 'framer-motion';

interface MotionWrapperProps {
  children: React.ReactNode;
  className?: string;
  initial?: Target;
  animate?: Target;
  transition?: Transition;
}

export function MotionSection({ children, className, initial, animate, transition }: MotionWrapperProps) {
  return (
    <motion.div
      className={className}
      initial={initial}
      animate={animate}
      transition={transition}
    >
      {children}
    </motion.div>
  );
}
