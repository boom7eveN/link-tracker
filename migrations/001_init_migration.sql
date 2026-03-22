CREATE TABLE chats
(
    id         BIGINT PRIMARY KEY,
    username   TEXT,
    first_name TEXT,
    last_name  TEXT
);

CREATE INDEX idx_chats_username ON chats (username);

CREATE TABLE links
(
    id           BIGSERIAL PRIMARY KEY,
    url          TEXT                     NOT NULL UNIQUE,
    type         TEXT                     NOT NULL,
    last_updated TIMESTAMP WITH TIME ZONE NOT NULL
);

CREATE INDEX idx_links_url ON links (url);
CREATE INDEX idx_links_type_last_updated ON links (type, last_updated);

CREATE TABLE subscriptions
(
    id      BIGSERIAL PRIMARY KEY,
    chat_id BIGINT NOT NULL REFERENCES chats (id) ON DELETE CASCADE,
    link_id BIGINT NOT NULL REFERENCES links (id) ON DELETE CASCADE,
    UNIQUE (chat_id, link_id)
);

CREATE INDEX idx_subscriptions_chat_id ON subscriptions (chat_id);
CREATE INDEX idx_subscriptions_link_id ON subscriptions (link_id);

CREATE TABLE tags
(
    id   SERIAL PRIMARY KEY,
    name TEXT NOT NULL UNIQUE
);

CREATE TABLE subscription_tags
(
    subscription_id BIGINT  NOT NULL REFERENCES subscriptions (id) ON DELETE CASCADE,
    tag_id          INTEGER NOT NULL REFERENCES tags (id) ON DELETE CASCADE,
    PRIMARY KEY (subscription_id, tag_id)
);

CREATE INDEX idx_subscription_tags_tag_id ON subscription_tags (tag_id);
