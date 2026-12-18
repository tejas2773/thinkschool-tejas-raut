import http from 'k6/http';
import { check } from 'k6';

export const options = {
    vus: 10,
    duration: '60s',
    summaryTrendStats: ['med', 'p(99)']
};

export default function () {
    const response = http.get('http://localhost:5205/api/quotes/slow');

    check(response, {
        'Status is 200': (r) => r.status === 200
    });
}