-- Retrieve deadlock graphs from Extended Events

SELECT
    XEvent.value('@timestamp', 'datetime2') AS EventTimeUTC,
    XEvent.query('(data/value/deadlock)[1]') AS DeadlockGraph
FROM
(
    SELECT CAST(st.target_data AS XML) AS TargetData
    FROM sys.dm_xe_session_targets AS st
    JOIN sys.dm_xe_sessions AS s
        ON s.address = st.event_session_address
    WHERE s.name = 'system_health'
      AND st.target_name = 'ring_buffer'
) AS Data
CROSS APPLY TargetData.nodes(
    'RingBufferTarget/event[@name="xml_deadlock_report"]'
) AS Events(XEvent)
ORDER BY EventTimeUTC DESC;