package com.gamecube.taltalk;

import android.app.Activity;
import android.content.Context;
import android.graphics.Rect;
import android.os.Build;
import android.os.Bundle;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.ViewParent;
import android.view.accessibility.AccessibilityEvent;
import android.view.accessibility.AccessibilityManager;
import android.view.accessibility.AccessibilityNodeInfo;
import android.view.accessibility.AccessibilityNodeProvider;
import android.widget.FrameLayout;
import com.unity3d.player.UnityPlayer;

public final class TaltalkAccessibility {
    private static volatile GuideView guide;
    private static volatile boolean active;

    private TaltalkAccessibility() {}

    public static void attach(Activity activity, String receiver) {
        activity.runOnUiThread(() -> {
            removeGuide();
            ViewGroup content = activity.findViewById(android.R.id.content);
            if (content == null) return;
            GuideView next = new GuideView(activity, receiver);
            guide = next;
            content.addView(next, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        });
    }

    public static boolean isActive() { return active; }

    public static void publish(int page, String[] labels, int[] items) {
        GuideView view = guide;
        if (view != null) view.post(() -> view.update(page, labels, items));
    }

    public static void detach(Activity activity) {
        activity.runOnUiThread(() -> {
            GuideView view = guide;
            if (view != null && view.getContext() == activity) removeGuide();
        });
    }

    private static void removeGuide() {
        GuideView previous = guide;
        guide = null;
        active = false;
        if (previous != null && previous.getParent() instanceof ViewGroup) {
            ((ViewGroup)previous.getParent()).removeView(previous);
        }
    }

    private static final class GuideView extends View implements
        AccessibilityManager.TouchExplorationStateChangeListener,
        AccessibilityManager.AccessibilityStateChangeListener {
        private static final int NONE = -1;
        private static final int STRIDE = 6;
        private static final int FRACTION = 10_000;
        private final AccessibilityManager manager;
        private final String receiver;
        private final Rect hitRect = new Rect();
        private final int[] location = new int[2];
        private int page = NONE;
        private int focused = NONE;
        private int hovered = NONE;
        private String[] labels = new String[0];
        // ID, button flag, left, top, right, bottom. Bounds use fractions of the Unity display.
        private int[] items = new int[0];

        GuideView(Activity activity, String receiver) {
            super(activity);
            this.receiver = receiver;
            manager = (AccessibilityManager)activity.getSystemService(Context.ACCESSIBILITY_SERVICE);
            setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_YES);
            setFocusable(false);
            setClickable(false);
            setWillNotDraw(true);
        }

        @Override protected void onAttachedToWindow() {
            super.onAttachedToWindow();
            manager.addTouchExplorationStateChangeListener(this);
            manager.addAccessibilityStateChangeListener(this);
            updateActiveState();
        }

        @Override protected void onDetachedFromWindow() {
            manager.removeTouchExplorationStateChangeListener(this);
            manager.removeAccessibilityStateChangeListener(this);
            super.onDetachedFromWindow();
        }

        @Override public void onTouchExplorationStateChanged(boolean enabled) { updateActiveState(); }
        @Override public void onAccessibilityStateChanged(boolean enabled) { updateActiveState(); }

        private void updateActiveState() {
            active = manager.isEnabled() && manager.isTouchExplorationEnabled();
            setVisibility(active ? VISIBLE : GONE);
            if (!active) {
                focused = hovered = NONE;
                page = NONE;
                labels = new String[0];
                items = new int[0];
            }
        }

        private void update(int nextPage, String[] names, int[] newItems) {
            if (!active || names.length * STRIDE != newItems.length) return;
            if (nextPage != page || find(newItems, focused) < 0) clearVirtualFocus();
            if (nextPage != page || find(newItems, hovered) < 0) hover(NONE);
            page = nextPage;
            labels = names;
            items = newItems;
            sendAccessibilityEvent(AccessibilityEvent.TYPE_WINDOW_CONTENT_CHANGED);
        }

        private static int find(int[] packed, int id) {
            for (int i = 0; i < packed.length; i += STRIDE) if (packed[i] == id) return i;
            return -1;
        }

        private void bounds(int offset, Rect into) {
            into.set(items[offset + 2] * getWidth() / FRACTION, items[offset + 3] * getHeight() / FRACTION,
                items[offset + 4] * getWidth() / FRACTION, items[offset + 5] * getHeight() / FRACTION);
        }

        @Override public AccessibilityNodeProvider getAccessibilityNodeProvider() { return provider; }

        private final AccessibilityNodeProvider provider = new AccessibilityNodeProvider() {
            @Override public AccessibilityNodeInfo createAccessibilityNodeInfo(int id) {
                if (id == HOST_VIEW_ID) {
                    AccessibilityNodeInfo root = AccessibilityNodeInfo.obtain(GuideView.this);
                    GuideView.this.onInitializeAccessibilityNodeInfo(root);
                    for (int i = 0; i < items.length; i += STRIDE) root.addChild(GuideView.this, items[i]);
                    return root;
                }
                int i = find(items, id);
                if (i < 0) return null;
                boolean button = items[i + 1] == 1;
                AccessibilityNodeInfo info = AccessibilityNodeInfo.obtain();
                info.setSource(GuideView.this, id);
                info.setParent(GuideView.this);
                info.setPackageName(getContext().getPackageName());
                info.setClassName(button ? "android.widget.Button" : "android.widget.TextView");
                info.setText(labels[i / STRIDE]);
                info.setEnabled(true);
                info.setVisibleToUser(isShown());
                info.setFocusable(true);
                if (Build.VERSION.SDK_INT >= 28) info.setScreenReaderFocusable(true);
                info.setClickable(button);
                info.setAccessibilityFocused(focused == id);
                info.addAction(focused == id ? AccessibilityNodeInfo.ACTION_CLEAR_ACCESSIBILITY_FOCUS :
                    AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS);
                if (button) info.addAction(AccessibilityNodeInfo.ACTION_CLICK);
                Rect rect = new Rect();
                bounds(i, rect);
                info.setBoundsInParent(rect);
                getLocationOnScreen(location);
                rect.offset(location[0], location[1]);
                info.setBoundsInScreen(rect);
                if (i > 0) info.setTraversalAfter(GuideView.this, items[i - STRIDE]);
                return info;
            }

            @Override public AccessibilityNodeInfo findFocus(int focus) {
                return focus == AccessibilityNodeInfo.FOCUS_ACCESSIBILITY && focused != NONE
                    ? createAccessibilityNodeInfo(focused) : null;
            }

            @Override public boolean performAction(int id, int action, Bundle arguments) {
                int offset = find(items, id);
                if (offset < 0) return false;
                if (action == AccessibilityNodeInfo.ACTION_ACCESSIBILITY_FOCUS) {
                    if (focused == id) return false;
                    clearVirtualFocus();
                    focused = id;
                    event(id, AccessibilityEvent.TYPE_VIEW_ACCESSIBILITY_FOCUSED);
                    return true;
                }
                if (action == AccessibilityNodeInfo.ACTION_CLEAR_ACCESSIBILITY_FOCUS && focused == id) {
                    clearVirtualFocus();
                    return true;
                }
                if (action != AccessibilityNodeInfo.ACTION_CLICK || items[offset + 1] != 1) return false;
                event(id, AccessibilityEvent.TYPE_VIEW_CLICKED);
                UnityPlayer.UnitySendMessage(receiver, "ActivateAccessibleControl", page + ":" + id);
                return true;
            }
        };

        private void clearVirtualFocus() {
            int old = focused;
            focused = NONE;
            if (old != NONE) event(old, AccessibilityEvent.TYPE_VIEW_ACCESSIBILITY_FOCUS_CLEARED);
        }

        @Override public boolean dispatchHoverEvent(MotionEvent event) {
            if (!active) return super.dispatchHoverEvent(event);
            if (event.getActionMasked() == MotionEvent.ACTION_HOVER_EXIT) {
                hover(NONE);
                return true;
            }
            if (event.getActionMasked() == MotionEvent.ACTION_HOVER_ENTER ||
                event.getActionMasked() == MotionEvent.ACTION_HOVER_MOVE) {
                int target = NONE;
                for (int i = items.length - STRIDE; i >= 0; i -= STRIDE) {
                    bounds(i, hitRect);
                    if (!hitRect.contains((int)event.getX(), (int)event.getY())) continue;
                    target = items[i];
                    if (items[i + 1] == 1) break;
                }
                hover(target);
                return target != NONE;
            }
            return false;
        }

        private void hover(int next) {
            if (hovered == next) return;
            int old = hovered;
            hovered = next;
            if (next != NONE) event(next, AccessibilityEvent.TYPE_VIEW_HOVER_ENTER);
            if (old != NONE) event(old, AccessibilityEvent.TYPE_VIEW_HOVER_EXIT);
        }

        private void event(int id, int type) {
            int i = find(items, id);
            ViewParent parent = getParent();
            if (i < 0 || parent == null || !active) return;
            AccessibilityEvent event = AccessibilityEvent.obtain(type);
            event.setSource(this, id);
            event.setClassName(items[i + 1] == 1 ? "android.widget.Button" : "android.widget.TextView");
            event.setPackageName(getContext().getPackageName());
            event.setEnabled(true);
            event.getText().add(labels[i / STRIDE]);
            parent.requestSendAccessibilityEvent(this, event);
        }
    }
}
