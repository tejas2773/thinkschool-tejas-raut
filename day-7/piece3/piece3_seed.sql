-- Day 7 Piece 3 | Run once in a new SQLite database.
-- Sample text and author pairings are illustrative.
PRAGMA foreign_keys = ON;
BEGIN TRANSACTION;

CREATE TABLE Quotes (
    Id INTEGER PRIMARY KEY,
    Author TEXT NOT NULL,
    "Text" TEXT NOT NULL
);

CREATE TABLE Tags (
    Id INTEGER PRIMARY KEY,
    QuoteId INTEGER NOT NULL,
    TagName TEXT NOT NULL,
    FOREIGN KEY (QuoteId) REFERENCES Quotes(Id),
    UNIQUE (QuoteId, TagName)
);

CREATE TABLE Sets (
    Id INTEGER PRIMARY KEY,
    QuoteId INTEGER NOT NULL,
    SetName TEXT NOT NULL,
    FOREIGN KEY (QuoteId) REFERENCES Quotes(Id),
    UNIQUE (QuoteId, SetName)
);

INSERT INTO Quotes (Id, Author, "Text") VALUES
    (1, 'Einstein', 'Stay curious'),
    (2, 'Einstein', 'Keep learning'),
    (3, 'APJ Kalam', 'Dream big'),
    (4, 'Steve Jobs', 'Think different'),
    (5, 'Newton', 'Never stop learning');

INSERT INTO Tags (Id, QuoteId, TagName) VALUES
    (1, 1, 'Science'),
    (2, 2, 'Knowledge'),
    (3, 3, 'Motivation'),
    (4, 4, 'Innovation'),
    (5, 2, 'Science');

INSERT INTO Sets (Id, QuoteId, SetName) VALUES
    (1, 1, 'classic'),
    (2, 2, 'modern'),
    (3, 3, 'modern'),
    (4, 4, 'modern'),
    (5, 5, 'classic');

COMMIT;
