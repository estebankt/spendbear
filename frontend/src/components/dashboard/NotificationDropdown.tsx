'use client';

import { AnimatePresence } from 'motion/react';
import * as m from 'motion/react-m';
import { useCallback, useRef, useState } from 'react';
import { useDismiss } from '@/lib/hooks/use-dismiss';
import { useCurrentUser } from '@/lib/hooks/use-identity';
import { useMarkAllNotificationsRead, useMarkNotificationRead, useNotifications, useUnreadCount } from '@/lib/hooks/use-notifications';
import { cn, formatDate } from '@/lib/utils';
import Icon from '@/components/ui/Icon';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';

export default function NotificationDropdown() {
  const [isOpen, setIsOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);
  
  // A new customer has no account for a moment, and the API refuses until then
  const hasAccount = !!useCurrentUser().data;
  const { data: unreadCount = 0 } = useUnreadCount(hasAccount);
  const query = useNotifications({ pageSize: 10, pageNumber: 1 }, hasAccount && isOpen);
  const { data: notificationsData, isLoading } = query;
  const markReadMutation = useMarkNotificationRead();
  const markAllRead = useMarkAllNotificationsRead();
  
  const notifications = notificationsData?.items || [];

  useDismiss(dropdownRef, isOpen, useCallback(() => setIsOpen(false), []));

  const handleMarkRead = (id: string, e: React.MouseEvent) => {
    e.stopPropagation();
    markReadMutation.mutate(id);
  };

  return (
    // On phones the panel spans the top bar instead of hanging off the button
    <div className="md:relative" ref={dropdownRef}>
      <button
        type="button"
        onClick={() => setIsOpen(!isOpen)}
        aria-expanded={isOpen}
        aria-label={unreadCount > 0 ? `Notifications, ${unreadCount} unread` : 'Notifications'}
        className="relative flex h-9 w-9 items-center justify-center rounded-control text-muted transition-colors hover:bg-sunken hover:text-ink"
      >
        <Icon name="notifications" />
        {unreadCount > 0 && (
          <span className="absolute right-1.5 top-1.5 h-2 w-2 rounded-full border border-surface bg-accent" />
        )}
      </button>

      <AnimatePresence>
        {isOpen && (
          <m.div
            initial={{ opacity: 0, y: -4 }}
            animate={{ opacity: 1, y: 0 }}
            exit={{ opacity: 0, y: -4 }}
            className="absolute inset-x-2 top-full z-40 mt-1 overflow-hidden md:inset-x-auto md:left-0 md:w-80 rounded-card border border-control bg-surface"
          >
            <div className="flex items-baseline justify-between border-b px-card py-3">
              <h2 className="text-sm font-semibold text-ink">Notifications</h2>
              {unreadCount > 0 && (
                <span className="flex gap-3 text-xs text-muted">
                  {unreadCount} unread
                  <button
                    type="button"
                    onClick={() => markAllRead.mutate()}
                    disabled={markAllRead.isPending}
                    className="font-medium text-accent hover:underline disabled:opacity-50"
                  >
                    Mark all as read
                  </button>
                </span>
              )}
            </div>

            <div className="max-h-96 overflow-y-auto">
              {isLoading ? (
                <SkeletonRows rows={3} label="Loading notifications" />
              ) : !notificationsData ? (
                <LoadError title="Notifications could not be loaded" query={query} />
              ) : notifications.length === 0 ? (
                <StateMessage kind="empty" title="No notifications" description="Budget warnings show up here." />
              ) : (
                <ul className="divide-y">
                  {notifications.map((notification) => {
                    const unread = notification.status !== 'Read';
                    const isBudgetWarning = notification.type === 'BudgetWarning';
                    const isBudgetExceeded = notification.type === 'BudgetExceeded';
                    return (
                      <li
                        key={notification.id}
                        className="flex gap-2.5 px-card py-3 transition-colors hover:bg-sunken"
                        onClick={() => unread && markReadMutation.mutate(notification.id)}
                      >
                        <Icon
                          name={isBudgetExceeded ? 'error' : isBudgetWarning ? 'warning' : 'notifications'}
                          className={cn(
                            'mt-px',
                            isBudgetExceeded ? 'text-negative' : isBudgetWarning ? 'text-warning' : 'text-muted'
                          )}
                        />
                        <div className="min-w-0 flex-1">
                          <p className={cn('text-[13px]', unread ? 'font-medium text-ink' : 'text-muted')}>
                            {notification.title}
                          </p>
                          <p className="text-xs text-muted">{notification.message}</p>
                          <p className="mt-1 flex justify-between text-xs text-muted">
                            {formatDate(notification.createdAt)}
                            {unread && (
                              <button
                                type="button"
                                onClick={(e) => handleMarkRead(notification.id, e)}
                                className="font-medium text-accent hover:underline"
                              >
                                Mark as read
                              </button>
                            )}
                          </p>
                        </div>
                      </li>
                    );
                  })}
                </ul>
              )}
            </div>
          </m.div>
        )}
      </AnimatePresence>
    </div>
  );
}
