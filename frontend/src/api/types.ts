export interface UserSummary {
  id: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
}
export interface Account extends UserSummary {
  email: string;
  bio: string;
  createdAt: string;
}
export interface Profile extends UserSummary {
  bio: string;
  createdAt: string;
  followerCount: number;
  followingCount: number;
  isFollowedByMe: boolean;
  pinnedPostId: string | null;
}
export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  user: Account;
}
export interface Session {
  id: string;
  createdAt: string;
  expiresAt: string;
  isCurrent: boolean;
}
export interface CursorPage<T> {
  items: T[];
  nextCursor: string | null;
}
export interface NumberPage<T> {
  items: T[];
  page: number;
  pageSize: number;
  hasMore: boolean;
}
export interface Suggestion {
  user: UserSummary;
  mutualFollowCount: number;
  followerCount: number;
}
export interface Post {
  id: string;
  author: UserSummary;
  content: string;
  createdAt: string;
  updatedAt: string | null;
  likeCount: number;
  commentCount: number;
  isLikedByMe: boolean;
  isBookmarkedByMe: boolean;
  bookmarkedAt: string | null;
  isPinned: boolean;
  hasImage: boolean;
}
export interface Bookmark {
  post: Post;
  savedAt: string;
}
export interface Comment {
  id: string;
  postId: string;
  parentCommentId: string | null;
  author: UserSummary;
  content: string | null;
  createdAt: string;
  updatedAt: string | null;
  isDeleted: boolean;
  replyCount: number;
}
export interface Notification {
  id: string;
  type: "Follow" | "PostLike" | "Comment" | "Reply";
  actor: UserSummary;
  postId: string | null;
  commentId: string | null;
  createdAt: string;
  readAt: string | null;
}
export interface NotificationPage extends CursorPage<Notification> {
  unreadCount: number;
}
export interface Message {
  id: string;
  sequence: number;
  conversationId: string;
  senderId: string;
  content: string;
  createdAt: string;
}
export interface Conversation {
  id: string;
  otherUser: UserSummary;
  createdAt: string;
  lastActivityAt: string;
  lastMessage: Message | null;
  unreadCount: number;
}
export interface MessagePage {
  items: Message[];
  nextBefore: number | null;
}
export interface Report {
  id: string;
  reporterId: string;
  targetType: "Post" | "Comment" | "User";
  targetId: string;
  targetPreview: string;
  reason: string;
  status: "Pending" | "Resolved" | "Dismissed";
  createdAt: string;
  resolvedById: string | null;
  resolvedAt: string | null;
  decision: string | null;
  resolutionNotes: string | null;
}
